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
using SmartImage.Lib.Utilities.Diagnostics;
using SmartImage.UI2.Controls;
using SmartImage.UI2.Utilities;

// ReSharper disable InconsistentNaming

namespace SmartImage.UI2.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{

	private static readonly TimeSpan s_clipboardPollInterval = TimeSpan.FromSeconds(1);

	// todo: use different CTS for different operations

	private CancellationTokenSource m_superCts = new();
	private CancellationTokenSource m_scanCts  = new();
	private CancellationTokenSource m_gdlCts   = new();

	/* Command CanExecute sources; must be assigned before the commands are first accessed */

	private readonly IObservable<bool> m_canUpload;

	private readonly IObservable<bool> m_canSearch;

	private readonly IObservable<bool> m_canOpenItem;

	public IReadOnlyList<UploadEngineOption> UploadEngineOptions { get; }

	public IReadOnlyList<ReactiveEnumOption<SearchEngineOptions>> SearchEngineItems { get; }

	public IReadOnlyList<ReactiveEnumOption<SearchEngineOptions>> PriorityEngineItems { get; }

	public ObservableCollection<IResultItem> Items { get; } = [];

	private readonly List<string> m_inputBlacklist;

	private SearchClient m_client;

#region Reactive properties

	[Reactive]
	public partial SearchConfig Config { get; private set; }

	[Reactive]
	public partial SearchQuery? Query { get; private set; }

	[Reactive]
	public partial string? Input { get; set; }

	/// <summary>
	/// <see cref="AllocImageLoader"/> key of the displayed image (for <c>AdvancedImage.Source</c>)
	/// </summary>
	[Reactive]
	public partial string? Image { get; private set; }

	[Reactive]
	public partial double Progress { get; private set; }

	[Reactive]
	public partial IResultItem? SelectedItem { get; set; }

	/// <summary>
	/// <see cref="ResultItemViewModel"/>> of <see cref="SelectedItem"/>, or <c>null</c> if nothing is selected.
	/// </summary>
	[ObservableAsProperty]
	public partial ResultItemViewModel? SelectedItemViewModel { get; }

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

#endregion

	public MainWindowViewModel()
	{
		m_inputBlacklist = new List<string>();

		Config           = new SearchConfig();

		SearchEngineItems = ReactiveEnumUtilities.CreateOptions(ValidSearchOptions, this.WhenAnyValue(static x => x.Config.SearchEngines),
		                                                        () => { return Config.SearchEngines; }, v => { Config.SearchEngines = v; });

		PriorityEngineItems = ReactiveEnumUtilities.CreateOptions(ValidPriorityOptions, this.WhenAnyValue(static x => x.Config.PriorityEngines),
		                                                          () => { return Config.PriorityEngines; }, v => { Config.PriorityEngines = v; });


		/* Command conditions */

		/* Can upload */

		var inputValid = this.WhenAnyValue(static mwvm => mwvm.Input, IsValidInput);

		var isUploaded = Signal.Switch(this.WhenAnyValue(static x => x.Query)
		                                   .Select(static q => q?.WhenAnyValueUnsafe(static y => y.IsUploaded)
		                                                       ?? Signal.Emit(false)));

		m_canUpload = inputValid.CombineLatest(isUploaded, static (input, uploaded) => input && !uploaded);

		/* Can search item */

		m_canSearch = inputValid.CombineLatest(isUploaded, static (input, uploaded) => input && uploaded);

		/* Can open item */

		m_canOpenItem = this.WhenAnyValue(static x => x.SelectedItem, static item => item?.Url is not null);

		/* Upload engine: dispose the previous engine whenever the selection changes */

		UploadEngineOptions = ValidUploadOptions;

		var uploadEngineLifetime = new SwapDisposable().DisposeWith(Disposables);

		_uploadEngineHelper = this.WhenAnyValue(static mwvm => mwvm.Config.UploadEngine)
		                          .Select(static ue => BaseUploadEngine.GetUploadEngine(ue))
		                          .Do(ue => uploadEngineLifetime.Disposable = ue)
		                          .ToProperty(this, static x => x.UploadEngine)
		                          .DisposeWith(Disposables);

		/* Selected item */

		var metadataLifetime = new SwapDisposable().DisposeWith(Disposables);

		_selectedItemViewModelHelper = this.WhenAnyValue(static mwvm => mwvm.SelectedItem)
		                                   .Select(static item => item is null ? null : new ResultItemViewModel(item))
		                                   .Do(vm => metadataLifetime.Disposable = vm)
		                                   .ToProperty(this, static mwvm => mwvm.SelectedItemViewModel)
		                                   .DisposeWith(Disposables);

		this.WhenAnyValue(static mwvm => mwvm.SelectedItem)
		    .KeepNotNull()
		    .Subscribe(item => Image = GetImage(item))
		    .DisposeWith(Disposables);

		/* Clipboard: poll when enabled, no valid input, and not uploaded */

		var shouldPoll = this.WhenAnyValue(static mwvm => mwvm.Input, static mwvm => mwvm.Config.Clipboard,
		                                   (input, clipboard) => clipboard && !IsValidInput(input))
		                     .CombineLatest(isUploaded, static (inpCb, uploaded)=> inpCb && !uploaded)
		                     .DistinctUntilChanged();

		Signal.Switch(shouldPoll.Select(poll => poll
			                                        ? Signal.Every(s_clipboardPollInterval, RxSchedulers.MainThreadScheduler)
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
		             ThrownExceptions(ScanItemCommand, "Scan"),
		             ThrownExceptions(HashItemCommand, "Hash"),
		             ThrownExceptions(GalleryDLItemCommand, "gallery-dl"),
		             ThrownExceptions(ReloadCommand, "Reload")
		      )
		      .Subscribe(OnCommandError)
		      .DisposeWith(Disposables);

	}

#region Commands

	[ReactiveCommand(CanExecute = nameof(m_canUpload))]
	private async Task<bool> UploadAsync()
	{
		ErrorMessage = null;

		var inputTrim = Input?.Trim('\"');
		Query = await SearchQuery.TryCreateAsync(inputTrim);

		if (Query == SearchQuery.Null) {
			m_inputBlacklist.Add(Input);
			Input = null;
			return false;
		}

		bool isReady = false;

		isReady = await Query.TryUploadAsync(UploadEngine);

		if (isReady) {
			// todo: verify
			Trace.Assert(Query.Upload != null);
			Image = AllocImageLoader.GetKey(Query.AllocImage);
		}


		return isReady;
	}

	[ReactiveCommand(CanExecute = nameof(m_canSearch))]
	private async Task SearchAsync()
	{
		// Capture once: m_superCts is replaced by Cancel/Clear
		var token = m_superCts.Token;

		ErrorMessage = null;
		Progress     = 0;

		// New search replaces any previous results
		Items.Clear();

		m_client = new SearchClient(Config);

		try {
			var searchTask = m_client.RunSearchAsync(Query, token);

			// RunSearchAsync opens the channel synchronously, before its first await
			var reader = m_client.ResultChannel.Reader;
			var writer = m_client.ResultChannel.Writer;

			// Release the reader if the search fails before completing the channel
			_ = searchTask.ContinueWith(static (_, state) => ((ChannelWriter<SearchResult>) state!).TryComplete(),
			                            writer, TaskScheduler.Default);

			var count = m_client.Engines.Count();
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
		await m_superCts.CancelAsync();
		m_superCts.Dispose();
		m_superCts = new CancellationTokenSource();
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

		m_client?.Dispose();
		m_inputBlacklist.Clear();

		Image = null;
		AllocImageLoader.ClearCache();
	}

	[ReactiveCommand]
	private async Task ReloadAsync()
	{
		await CancelAsync();

		/*Items.Clear();
		Input        = null;*/

		m_client?.Dispose();

		m_client                  = new SearchClient(Config);
		m_client.ReapplyConfigSet = true;

		m_inputBlacklist.Clear();
	}

	[ReactiveCommand(CanExecute = nameof(m_canOpenItem))]
	private void OpenItem()
	{
		if (SelectedItem?.Url is { } url) {
			SearchClient.OpenResult(url);
		}
	}

	[ReactiveCommand]
	private async Task ScanItemAsync(IResultItem? item)
	{
		if (item is not IScannableItem scannable || scannable is {HasScannedItems: true}) {
			return;
		}

		var ch = Channel.CreateUnbounded<ScannedResultItem>(new UnboundedChannelOptions()
		{
			SingleWriter = true,
		});

		var task  =  ImageScanner.ScanAsync(scannable, ch.Writer, m_scanCts.Token);
		var index = Items.IndexOf(scannable) + 1;

		while (await ch.Reader.WaitToReadAsync(m_scanCts.Token)) {
			if (ch.Reader.TryRead(out var scnItem)) {
				scannable.ScannedItems.Add(scnItem);
				Items.Insert(index++, scnItem);
			}
		}
		await task;
		

		/*var ok = await scannable.ScanAsync(m_superCts.Token);

		if (!ok) {
			return;
		}

		scannable.TryCalculateSimilarity(Query?.AllocImage);

		// ScanAsync returns early (true) if the item was already scanned,
		// so only insert children that are not already displayed
		var index = Items.IndexOf(scannable) + 1;

		foreach (var child in scannable.ScannedItems.Where(x => !Items.Contains(x)).ToList()) {
			Items.Insert(index++, child);
		}*/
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

		var token   = m_superCts.Token;
		var ch      = Channel.CreateUnbounded<Url>();
		var gdlTask = ImageScanner.RunGalleryDLAsync(sri.Url, ch.Writer, token);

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

	private bool IsValidInput(string? x)
	{
		return !m_inputBlacklist.Contains(x) && AllocImageStream.IsValidSourceType(x);
	}

	/// <returns><see cref="AllocImageLoader"/> key for <paramref name="item"/>'s image, falling back to the query image</returns>
	private string? GetImage(IResultItem item)
	{
		// Use query image if item does not have an image
		if (item is not IAllocImageView<IAllocImage> { AllocImage: { HasSource: true } allocImg }) {
			return Query?.AllocImage is { HasSource: true } queryAlloc
				       ? AllocImageLoader.GetKey(queryAlloc)
				       : null;
		}

		// Decoding/caching is handled by the loader pipeline
		return AllocImageLoader.GetKey(allocImg);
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

}