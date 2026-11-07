// Author: Deci | Project: SmartImage.UI2 | Name: ResultItemViewModel.cs
// Date: 2026/11/07

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.SourceGenerators;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Images.Alloc;

namespace SmartImage.UI2.ViewModels;

/// <summary>
/// A single name/value metadata row.
/// </summary>
public sealed record ResultMetadataEntry(string Name, string Value);

/// <summary>
/// Exposes the metadata of a specific <see cref="IResultItem"/> for display.
/// </summary>
/// <remarks>
/// Does not own <see cref="Item"/>; disposing this only detaches from its change notifications.
/// </remarks>
public sealed partial class ResultItemViewModel : ViewModelBase
{

	public IResultItem Item { get; }

	/// <summary>
	/// All non-empty metadata, as name/value rows.
	/// </summary>
	[Reactive]
	public partial IReadOnlyList<ResultMetadataEntry> Entries { get; private set; }

	public ResultItemViewModel(IResultItem item)
	{
		ArgumentNullException.ThrowIfNull(item);

		Item    = item;
		Entries = BuildEntries();

		var changed = PropertyChanges(Item);

		if (AllocImage is INotifyPropertyChanged allocNotify) {
			changed = changed.Merge(PropertyChanges(allocNotify));
		}

		// Items may raise from worker threads (e.g. hashing via Task.Run)
		changed.ObserveOn(RxSchedulers.MainThreadScheduler)
		       .Subscribe(_ => Refresh())
		       .DisposeWith(Disposables);
	}

#region Origin

	public BaseSearchEngine? Engine => Item.Root?.Engine;

	public string? EngineName => Engine?.Name;

	public SearchEngineOptions? EngineOption => Engine?.Option;

	public bool IsRaw => Item.IsRaw;

	public bool IsChild => Item is IChildResultItem { IsChild: true };

	public IResultItem? Parent => (Item as IChildResultItem)?.Parent;

	public string? Url => Item.Url?.ToString();

#endregion

#region Metadata

	public string? Title => Item.Title;

	public string? Source => Item.Source;

	public string? Artist => Item.Artist;

	public string? Description => Item.Description;

	public string? Character => Item.Character;

	public string? Site => Item.Site;

	public DateTime? Time => Item.Time;

	public int? Width => Item.Width;

	public int? Height => Item.Height;

	public string? Dimensions => Item is { Width: { } w, Height: { } h } ? $"{w}x{h}" : null;

	public double? Similarity => Item.Similarity;

	public ulong? Hash => Item.Hash;

	public string? HashHex => Item.Hash is { } h ? h.ToString("X16") : null;

#endregion

#region Search result item

	public double? Score => (Item as SearchResultItem)?.Score;

	public string? Thumbnail => (Item as SearchResultItem)?.Thumbnail?.ToString();

	public string? ThumbnailTitle => (Item as SearchResultItem)?.ThumbnailTitle;

	public object? ExtraData => (Item as SearchResultItem)?.ExtraData;

	public int ScannedCount => (Item as IScannableItem)?.ScannedItems.Count ?? 0;

#endregion

#region Image

	public IAllocImage? AllocImage => (Item as IAllocImageView<IAllocImage>)?.AllocImage;

	public long? FileSize => AllocImage?.Length;

	public string? ImageFormat => AllocImage is { HasImage: true } ai ? ai.ImageFormat?.Name : null;

#endregion

	private void Refresh()
	{
		if (IsDisposed) {
			return;
		}

		// Properties are pass-through and several are derived, so refresh all
		this.RaisePropertyChanged(String.Empty);
		Entries = BuildEntries();
	}

	private IReadOnlyList<ResultMetadataEntry> BuildEntries()
	{
		var list = new List<ResultMetadataEntry>();

		void Add(string name, object? value)
		{
			var str = value switch
			{
				null           => null,
				string s       => s,
				IFormattable f => f.ToString(null, CultureInfo.CurrentCulture),
				_              => value.ToString()
			};

			if (!String.IsNullOrWhiteSpace(str)) {
				list.Add(new ResultMetadataEntry(name, str));
			}
		}

		Add("Engine", EngineName);
		Add("URL", Url);
		Add("Title", Title);
		Add("Source", Source);
		Add("Artist", Artist);
		Add("Character", Character);
		Add("Description", Description);
		Add("Site", Site);
		Add("Time", Time);
		Add("Dimensions", Dimensions);
		Add("Similarity", Similarity is { } sim ? $"{sim:0.##}%" : null);
		Add("Hash", HashHex);
		Add("Score", Score is { } score and >= 0 ? $"{score:0.##}" : null);
		Add("Thumbnail", Thumbnail);
		Add("Thumbnail title", ThumbnailTitle);
		Add("Format", ImageFormat);
		Add("File size", FileSize is { } len ? FormatBytes(len) : null);
		Add("Scanned items", ScannedCount > 0 ? ScannedCount : null);
		Add("Parent", Parent?.Url);
		Add("Raw", IsRaw ? "Yes" : null);
		Add("Extra data", ExtraData);

		return list;
	}

	private static IObservable<PropertyChangedEventArgs> PropertyChanges(INotifyPropertyChanged source)
	{
		return Signal.FromEventPattern<PropertyChangedEventHandler, PropertyChangedEventArgs>(
			                 h => source.PropertyChanged += h,
			                 h => source.PropertyChanged -= h)
		             .Select(static e => e.EventArgs);
	}

	private static string FormatBytes(long bytes)
	{
		string[] units = ["B", "KB", "MB", "GB"];
		double   size  = bytes;
		int      i     = 0;

		while (size >= 1024 && i < units.Length - 1) {
			size /= 1024;
			i++;
		}

		return $"{size:0.##} {units[i]}";
	}

}
