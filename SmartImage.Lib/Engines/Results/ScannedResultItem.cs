// Author: Deci | Project: SmartImage.Lib | Name: ScannedResultItem.cs
// Date: 2026/02/26 @ 22:02:21

using System.ComponentModel;
using CoenM.ImageHash;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Model;
using SmartImage.Lib.Utilities;

// ReSharper disable UnusedVariable

// ReSharper disable UnassignedGetOnlyAutoProperty

namespace SmartImage.Lib.Engines.Results;

public class ScannedResultItem : IChildResultItem, IAllocImageView<IAllocImage>, IResultItem, IParseableResultImage<ScannedResultItem>
{

	public SearchResult Root { get; }

	public bool IsRaw { get; }

	public IResultItem Parent { get; }

	[MNNW(true, nameof(Parent))]
	public bool IsChild { get; }

	public IAllocImage AllocImage { get; }

	public int SubIndex => ((IScannableItem) Parent).ScannedItems.IndexOf(this);

	public int? Width
	{
		get => AllocImage?.Width ?? Parent.Width;
		set { }
	}

	public int? Height
	{
		get => AllocImage?.Height ?? Parent.Height;
		set { }
	}

	public string Title
	{
		get => field ?? Parent.Title;
		internal set;
	}

	public string Source
	{
		get => field ?? Parent.Source;
		internal set;
	}

	public string Artist
	{
		get => field ?? Parent.Artist;
		internal set;
	}

	public string Description
	{
		get => field ?? Parent.Description;
		internal set;
	}

	public string Character
	{
		get => field ?? Parent.Character;
		internal set;
	}

	public string Site
	{
		get => field ?? Parent.Site;
		internal set;
	}

	public DateTime? Time
	{
		get => field ?? Parent.Time;
		internal set;
	}

	public double Score
	{
		get
		{
			double score;
			var    parScore = score = Parent.Score;

			if (AllocImage is { HasImage: true }) {
				score += 4;
			}

			return score;
		}
	}


	public double? Similarity
	{
		get => field ?? Parent.Similarity;
		set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(HasSimilarity));
			}
		}
	}

	public ulong? PerceptualHash
	{
		get => field ?? Parent.PerceptualHash;
		set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(HasPerceptualHash));
			}
		}
	}

	[MNNW(true, nameof(Width), nameof(Height))]
	public bool HasDimensions => Width is not null && Height is not null;

	[MNNW(true, nameof(Similarity))]
	public bool HasSimilarity => Similarity is not null;

	[MNNW(true, nameof(PerceptualHash))]
	public bool HasPerceptualHash => PerceptualHash is not null;

	public Url Url => ((AllocImageUrl) AllocImage).Url;

	internal ScannedResultItem(IResultItem parent, IAllocImage allocImg = null)
	{
		Parent     = parent;
		Root       = parent.Root;
		IsChild    = true;
		AllocImage = allocImg ?? new AllocImageUrl(parent.Url);
	}

	public static ScannedResultItem Parse(IResultItem paItem, IAllocImage allocImage)
	{
		return new ScannedResultItem(paItem, allocImage);
	}

	/*public static async Task<ScannedResultItem> FromSourceAsync(IResultItem       src, bool autoInit = true, bool autoDisposeOnError = true,
	                                                            CancellationToken ct = default)
	{
		var ai = await AllocImageStream.FromSourceAsync(src.Url, autoInit, autoDisposeOnError, ct);
		return new ScannedResultItem(src, ai);
	}*/

	public event PropertyChangedEventHandler PropertyChanged;

	public bool CalculateHash()
	{
		if (!HasPerceptualHash && AllocImage is { HasSource: true }) {
			using var hashStream = AllocImage.GetSource();
			PerceptualHash = HashExtensions.PHasher.Hash(hashStream);
		}

		return HasPerceptualHash;
	}

	public bool TryCalculateSimilarity(IPerceptualHash hashable)
	{
		if (this is IPerceptualHash h) {
			Similarity = CompareHash.Calculate(h, hashable);
		}

		return HasSimilarity;
	}

	private void OnPropertyChanged([CMN] string propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	private bool SetField<T>(ref T field, T value, [CMN] string propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
			return false;

		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}

	public void Dispose()
	{
		AllocImage?.Dispose();
	}

	public override string ToString()
	{
		return $"[Scanned] | Parent: {Parent} | {AllocImage}";
	}

}