// Author: Deci | Project: SmartImage.UI2 | Name: MainWindowViewModel.cs
// Date: 2025/08/06 @ 11:08:36

#region Global usings

global using IAvImage = Avalonia.Media.IImage;

#endregion

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input.Platform;
using Avalonia.Logging;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using ReactiveUI;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.SourceGenerators;
using SmartImage.Lib;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.Images;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Model;
using SmartImage.UI2.Controls;

// ReSharper disable InconsistentNaming

namespace SmartImage.UI2.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{

	private static readonly ConditionalWeakTable<IAllocImage, IAvImage> s_imageCache = new();

	private static readonly TimeSpan ClipboardPollInterval = TimeSpan.FromSeconds(1);

	// todo: use different CTS for different operations

	private CancellationTokenSource m_cts = new();

	/* Command CanExecute sources; must be assigned before the commands are first accessed */

	private readonly IObservable<bool> m_canUpload;

	private readonly IObservable<bool> m_canSearch;

	private readonly IObservable<bool> m_canOpenItem;

	public SearchConfig Config { get; }

	public IReadOnlyList<UploadEngineOption> UploadEngineOptions => ValidUploadOptions;

	public IReadOnlyList<ReactiveEnumOption<SearchEngineOptions>> SearchEngineItems { get; }

	public IReadOnlyList<ReactiveEnumOption<SearchEngineOptions>> PriorityEngineItems { get; }

	public ObservableCollection<IResultItem> Items { get; } = [];

#region Reactive properties

	[Reactive]
	public partial SearchClient Client { get; private set; }

	[Reactive]
	public partial SearchQuery? Query { get; private set; }

	[Reactive]
	public partial string? Input { get; set; }

	[Reactive]
	public partial IAvImage? Image { get; private set; }

	[Reactive]
	public partial double Progress { get; private set; }

	[Reactive]
	public partial IResultItem? SelectedItem { get; set; }

	/// <summary>
	/// Last error message, or <c>null</c> if there is none.
	/// </summary>
	[Reactive]
	public partial string? ErrorMessage { get; private set; }

	/// <summary>
	/// Upload engine selected by <see cref="SearchConfig.UploadEngine"/>.
	/// </summary>
	[ObservableAsProperty]
	public partial IUploadEngine? UploadEngine { get; }

	/// <summary>
	/// Metadata of <see cref="SelectedItem"/>, or <c>null</c> if nothing is selected.
	/// </summary>
	[ObservableAsProperty]
	public partial ResultItemViewModel? SelectedItemMetadata { get; }

#endregion

	public MainWindowViewModel()
	{
		Config = new SearchConfig();
		Client = new SearchClient(Config);

		SearchEngineItems = CreateEngineOptions(ValidSearchOptions,
		                                        this.WhenAnyValue(static x => x.Config.SearchEngines),
		                                        () =>
		                                        {
			                                        return Config.SearchEngines;
		                                        }, v =>
		                                        {
			                                        Config.SearchEngines = v;
		                                        });

		PriorityEngineItems = CreateEngineOptions(ValidPriorityOptions,
		                                          this.WhenAnyValue(static x => x.Config.PriorityEngines),
		                                          () => Config.PriorityEngines, v => Config.PriorityEngines = v);

		/* Command conditions */

		m_canUpload = this.WhenAnyValue(static x => x.Input, IsValidInput);

		var isUploaded = Signal.Switch(this.WhenAnyValue(static x => x.Query)
		                                   .Select(static q => q?.WhenAnyValueUnsafe(static y => y.IsUploaded)
		                                                       ?? Signal.Emit(false)));

		m_canSearch = m_canUpload.CombineLatest(isUploaded, static (input, uploaded) => input && uploaded);

		m_canOpenItem = this.WhenAnyValue(static x => x.SelectedItem, static item => item?.Url is not null);

		/* Upload engine: dispose the previous engine whenever the selection changes */

		var uploadEngineLifetime = new SwapDisposable().DisposeWith(Disposables);

		_uploadEngineHelper = this.WhenAnyValue(static x => x.Config.UploadEngine)
		                          .Select(static ue => BaseUploadEngine.GetUploadEngine(ue))
		                          .Do(ue => uploadEngineLifetime.Disposable = ue)
		                          .ToProperty(this, static x => x.UploadEngine)
		                          .DisposeWith(Disposables);

		/* Selected item */

		var metadataLifetime = new SwapDisposable().DisposeWith(Disposables);

		_selectedItemMetadataHelper = this.WhenAnyValue(static x => x.SelectedItem)
		                                  .Select(static item => item is null ? null : new ResultItemViewModel(item))
		                                  .Do(vm => metadataLifetime.Disposable = vm)
		                                  .ToProperty(this, static x => x.SelectedItemMetadata)
		                                  .DisposeWith(Disposables);

		this.WhenAnyValue(static x => x.SelectedItem)
		    .KeepNotNull()
		    .Subscribe(item => Image = GetImage(item))
		    .DisposeWith(Disposables);

		/* Clipboard: poll while enabled and there is no valid input yet */

		var shouldPoll = this.WhenAnyValue(static x => x.Config.Clipboard, static x => x.Input,
		                                   static (clipboard, input) => clipboard && !IsValidInput(input))
		                     .DistinctUntilChanged();

		Signal.Switch(shouldPoll.Select(poll => poll ? Signal.Every(ClipboardPollInterval, RxSchedulers.MainThreadScheduler)
		                                                     .Select(_ => Signal.FromAsync(ReadClipboardAsync))
		                                                     .Concat()
			                                        : Signal.Emit<string?>(null)))
		      .KeepNotNull()
		      .Subscribe(input => Input = input)
		      .DisposeWith(Disposables);

		/* Errors from any command */

		Signal.Merge(ThrownExceptions(UploadCommand, "Upload"),
		             ThrownExceptions(SearchCommand, "Search"),
		             ThrownExceptions(ClearCommand, "Clear"),
		             ThrownExceptions(LoadItemCommand, "Scan"),
		             ThrownExceptions(HashItemCommand, "Hash"),
		             ThrownExceptions(GalleryDLItemCommand, "gallery-dl"))
		      .Subscribe(OnCommandError)
		      .DisposeWith(Disposables);
	}

	private static bool IsValidInput(string? x)
	{
		return AllocImageStream.IsValidSourceType(x);
	}

	private static ReactiveEnumOption<SearchEngineOptions>[] CreateEngineOptions(
		IEnumerable<SearchEngineOptions> options, IObservable<SearchEngineOptions> values,
		Func<SearchEngineOptions> getValue, Action<SearchEngineOptions> setValue)
	{
		return [.. options.Select(seo => new ReactiveEnumOption<SearchEngineOptions>(seo, values, getValue, setValue))];
	}

#region Commands

	[ReactiveCommand(CanExecute = nameof(m_canUpload))]
	private async Task<bool> UploadAsync()
	{
		ErrorMessage = null;

		Query = await SearchQuery.TryCreateAsync(Input?.Trim('\"'));

		var isReady = await Query.TryUploadAsync(UploadEngine);

		if (isReady) {
			Trace.Assert(Query.Upload != null);

			var allocImg = Query.AllocImage;

			Image = Bitmap.DecodeToWidth(allocImg.GetSource(), allocImg.Image.Width);
			s_imageCache.AddOrUpdate(allocImg, Image);
		}

		return isReady;
	}

	[ReactiveCommand(CanExecute = nameof(m_canSearch))]
	private async Task SearchAsync()
	{
		// Capture once: m_cts is replaced by Cancel/Clear
		var token = m_cts.Token;

		ErrorMessage = null;
		Progress     = 0;

		// New search replaces any previous results
		Items.Clear();

		try {
			var searchTask = Client.RunSearchAsync(Query, token);

			// RunSearchAsync opens the channel synchronously, before its first await
			var reader = Client.ResultChannel.Reader;
			var writer = Client.ResultChannel.Writer;

			// Release the reader if the search fails before completing the channel
			_ = searchTask.ContinueWith(static (_, state) => ((ChannelWriter<SearchResult>) state!).TryComplete(),
			                            writer, TaskScheduler.Default);

			var count = Client.Engines.Count();
			int c     = 0;

			while (await reader.WaitToReadAsync(token)) {
				var res = await reader.ReadAsync(token);

				// Don't add results from a search that was cancelled/cleared in the meantime
				token.ThrowIfCancellationRequested();

				foreach (var item in res.Results) {
					Items.Add(item);
				}

				Progress = (++c / (double) count) * 100d;
			}

			await searchTask;
		}
		catch (OperationCanceledException) {
			// Cancelled by the user
		}
	}

	[ReactiveCommand]
	private async Task CancelAsync()
	{
		await m_cts.CancelAsync();
		m_cts.Dispose();
		m_cts = new CancellationTokenSource();
	}

	[ReactiveCommand]
	private async Task ClearAsync()
	{
		await CancelAsync();

		Items.Clear();
		Input        = null;
		Progress     = 0;
		ErrorMessage = null;

		Query?.Dispose();
		Query = null;

		Client.Dispose();
		Client = new SearchClient(Config);

		Image = null;
	}

	[ReactiveCommand]
	private async Task ReloadAsync()
	{
		await CancelAsync();

		/*Items.Clear();
		Input        = null;*/
		
		Client.Dispose();
		Client = new SearchClient(Config);
		
		// Image = null;
	}

	[ReactiveCommand(CanExecute = nameof(m_canOpenItem))]
	private void OpenItem()
	{
		if (SelectedItem?.Url is { } url) {
			SearchClient.OpenResult(url);
		}
	}

	[ReactiveCommand]
	private async Task LoadItemAsync(IResultItem? item)
	{
		if (item is not IScannableItem scannable) {
			return;
		}

		var ok = await scannable.ScanAsync(m_cts.Token);

		if (!ok) {
			return;
		}

		scannable.TryCalculateSimilarity(Query?.AllocImage);

		// ScanAsync returns early (true) if the item was already scanned,
		// so only insert children that are not already displayed
		var index = Items.IndexOf(scannable) + 1;

		foreach (var child in scannable.ScannedItems.Where(x => !Items.Contains(x)).ToList()) {
			Items.Insert(index++, child);
		}
	}

	[ReactiveCommand]
	private async Task HashItemAsync(IResultItem? item)
	{
		if (item is ScannedResultItem { HasHash: false } scnItem) {
			await Task.Run(scnItem.CalculateHash);
		}

		// SearchResultItem/ScannedResultItem raise PropertyChanged for Similarity/Hash themselves
		if (item is { HasHash: true, HasSimilarity: false }) {
			item.TryCalculateSimilarity(Query?.AllocImage);
		}
	}

	[ReactiveCommand]
	private async Task GalleryDLItemAsync(IResultItem? item)
	{
		if (item is not IScannableItem { HasScannedItems: false } sri) {
			return;
		}

		var token   = m_cts.Token;
		var ch      = Channel.CreateUnbounded<Url>();
		var gdlTask = ImageScanner.RunGalleryDLAsync(((IUrl) sri).Url, ch.Writer, token);

		// Release the reader if gallery-dl fails or is cancelled without completing the writer
		_ = gdlTask.ContinueWith(static (_, state) => ((ChannelWriter<Url>) state!).TryComplete(),
		                         ch.Writer, TaskScheduler.Default);

		try {
			while (await ch.Reader.WaitToReadAsync(token)) {
				var res = await ch.Reader.ReadAsync(token);

				if (res is null) {
					continue;
				}

				var resAi = await AllocImageStream.FromSourceAsync(res, ct: token);

				if (resAi is { HasImage: true }) {
					var scn = new ScannedResultItem(sri, resAi);
					sri.ScannedItems.Add(scn);
					sri.TryCalculateSimilarity(Query?.AllocImage);

					Items.Insert(Items.IndexOf(sri) + sri.ScannedItems.Count, scn);
				}
			}
		}
		finally {
			await gdlTask;
		}
	}

#endregion

	private static IObservable<(string Operation, Exception Exception)> ThrownExceptions(
		IReactiveCommand command, string operation)
	{
		return command.ThrownExceptions.Select(e => (operation, e));
	}

	private void OnCommandError((string Operation, Exception Exception) error)
	{
		var (operation, e) = error;

		if (e is OperationCanceledException) {
			return;
		}

		Logger.Sink?.Log(LogEventLevel.Error, operation, this, $"{e}");
		ErrorMessage = $"{operation} failed: {e.Message}";
	}

	private IAvImage? GetImage(IResultItem item)
	{
		// Use query image if item does not have an image
		if (item is not IAllocImageView<IAllocImage> { AllocImage: { HasImage: true } allocImg }) {
			return Query?.AllocImage is { } queryAlloc && s_imageCache.TryGetValue(queryAlloc, out var queryImg)
				       ? queryImg
				       : null;
		}

		// Use cached image
		if (s_imageCache.TryGetValue(allocImg, out var cached)) {
			return cached;
		}

		// Add/update cached image
		using var stream = allocImg.GetSource();
		var       bitmap = new Bitmap(stream);

		s_imageCache.AddOrUpdate(allocImg, bitmap);

		return bitmap;
	}

	/// <returns>A valid input from the clipboard, or <c>null</c> if there is none</returns>
	private async Task<string?> ReadClipboardAsync()
	{
		try {
			var clipboard = Application.Current?.GetTopLevel()?.Clipboard;

			if (clipboard == null) {
				return null;
			}

			// Text takes precedence over a copied file
			var clipText = await clipboard.TryGetTextAsync();

			if (IsValidInput(clipText)) {
				return clipText;
			}

			var clipFile = await clipboard.TryGetFileAsync();

			if (clipFile?.TryGetLocalPath() is { } lp && IsValidInput(lp)) {
				return lp;
			}
		}
		catch (Exception e) {
			Logger.Sink?.Log(LogEventLevel.Error, nameof(ReadClipboardAsync), this, $"{e}");
		}

		return null;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && !IsDisposed) {
			m_cts.Cancel();
			m_cts.Dispose();
			Query?.Dispose();
			Client.Dispose();
		}

		base.Dispose(disposing);
	}

}
