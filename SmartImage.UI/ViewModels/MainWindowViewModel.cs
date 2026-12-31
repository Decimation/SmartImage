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
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input.Platform;
using Avalonia.Logging;
using Avalonia.Platform.Storage;
using ReactiveUI;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.SourceGenerators;
using SmartImage.Lib;
using SmartImage.Lib.Engines;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Images.Scan;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.Results;
using SmartImage.UI.Controls;
using SmartImage.UI.Model;
using SmartImage.UI.Utilities;
// ReSharper disable InconsistentNaming

namespace SmartImage.UI.ViewModels;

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

	private readonly IObservable<bool> m_notSearching;

	private readonly IObservable<bool> m_canScan;

	private readonly IObservable<bool> m_canGalleryDL;

	private readonly IObservable<bool> m_isBusy;

	private readonly IObservable<bool> m_isNotBusy;

	public IReadOnlyList<UploadEngineOption> UploadEngineOptions { get; }

	public IReadOnlyList<ReactiveEnumOption<SearchEngineOptions>> SearchEngineItems { get; }

	public IReadOnlyList<ReactiveEnumOption<SearchEngineOptions>> PriorityEngineItems { get; }

	/// <summary>
	/// Top-level result nodes; scanned items are nested as <see cref="ResultNode.Children"/>.
	/// </summary>
	public ObservableCollection<ResultNode> Items { get; } = [];

	private readonly List<string> m_inputBlacklist;

	private SearchClient m_client;

	private readonly CookiesSource m_cookies;

	private readonly ImageScanner m_scanner;
	private readonly ImageScanner m_gdlSCanner;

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

	/// <summary>
	/// Selected node in the results tree.
	/// </summary>
	[Reactive]
	public partial ResultNode? SelectedNode { get; set; }

	/// <summary>
	/// Item of <see cref="SelectedNode"/>.
	/// </summary>
	[ObservableAsProperty]
	public partial IResultItem? SelectedItem { get; }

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

	/// <summary>
	/// Whether the query image is currently being uploaded.
	/// </summary>
	[ObservableAsProperty]
	public partial bool IsUploading { get; }

	/// <summary>
	/// Whether the input field can be edited (not searching or uploading).
	/// </summary>
	[ObservableAsProperty]
	public partial bool IsInputEnabled { get; }

#endregion

	/// <summary>
	/// Used by the XAML designer; the application resolves the view model from its service provider
	/// </summary>
	public MainWindowViewModel() : this(new CookiesSource(), new SearchConfig(), new LaunchOptions()) { }

	public MainWindowViewModel(CookiesSource cookies, SearchConfig config, LaunchOptions options)
	{
		m_cookies        = cookies;
		m_inputBlacklist = new List<string>();

		Config = config;

		m_scanner = new ImageScanner
		{
			Options = ImageScannerOptions.Heuristic
		};

		m_gdlSCanner = new GalleryDLScanner
		{
			Options = m_scanner.Options
		};

		SearchEngineItems = ReactiveEnumUtilities.CreateOptions(ValidSearchOptions, this.WhenAnyValue(static mwvm => mwvm.Config.SearchEngines),
		                                                        () => Config.SearchEngines, sv => { Config.SearchEngines = sv; });

		PriorityEngineItems = ReactiveEnumUtilities.CreateOptions(ValidPriorityOptions, this.WhenAnyValue(static mwvm => mwvm.Config.PriorityEngines),
		                                                          () => { return Config.PriorityEngines; }, sv => { Config.PriorityEngines = sv; });


		/* Command conditions */

		/* Can upload */

		var inputValid = this.WhenAnyValue(static mwvm => mwvm.Input, IsValidInput);

		var isUploaded = Signal.Switch(this.WhenAnyValue(static x => x.Query)
		                                   .Select(static q => q?.WhenAnyValueUnsafe(static y => y.IsUploaded)
		                                                       ?? Signal.Emit(false)));

		m_canUpload = inputValid.CombineLatest(isUploaded, static (input, uploaded) => input && !uploaded);

		/* Selected item; must be assigned before m_canOpenItem observes it */

		_selectedItemHelper = this.WhenAnyValue(static mwvm => mwvm.SelectedNode, static node => node?.Item)
		                          .ToProperty(this, static mwvm => mwvm.SelectedItem)
		                          .DisposeWith(Disposables);

		/* Can search item */

		m_canSearch = inputValid.CombineLatest(isUploaded, static (input, uploaded) => input && uploaded);

		/* Can open item */

		m_canOpenItem = this.WhenAnyValue(static x => x.SelectedItem, static item => item?.Url is not null);

		/* Is not searching */

		m_notSearching = SearchCommand.IsExecuting.Select(static executing => !executing);

		/* Can scan / gallery-dl*/

		var selectedScanItem = Signal.Switch(this.WhenAnyValue(static mwvm => mwvm.SelectedNode)
		                                         .Select(static node =>
		                                         {
			                                         return node is null
				                                                ? Signal.Emit<IResultItem?>(null)
				                                                : ChildrenChanged(node)
				                                                  .Select(IResultItem? (_) => node.Item)
				                                                  .StartWith(node.Item);
		                                         })
		);

		m_canScan = selectedScanItem.Select(static item => item is IScannableItem { HasScannedItems: false })
		                            .DistinctUntilChanged();

		m_canGalleryDL = selectedScanItem.Select(static item => item is IScannableItem
		                                 {
			                                 /*HasScannedItems: false,*/ Url: not null
		                                 })
		                                 .DistinctUntilChanged();

		/* Is busy */

		m_isBusy = new[]
		           {
			           SearchCommand.IsExecuting,
			           UploadCommand.IsExecuting,
			           ScanItemCommand.IsExecuting,
			           GalleryDLItemCommand.IsExecuting,
			           HashItemCommand.IsExecuting,
		           }
		                     .CombineLatest(static states => states.Any(static x => x))
		                     .DistinctUntilChanged();

		m_isNotBusy = m_isBusy.Select(static x => !x);

		/* Input state: locked while searching or uploading */

		_isUploadingHelper = UploadCommand.IsExecuting
		                                  .DistinctUntilChanged()
		                                  .ToProperty(this, static mwvm => mwvm.IsUploading)
		                                  .DisposeWith(Disposables);

		_isInputEnabledHelper = SearchCommand.IsExecuting
		                                     .CombineLatest(UploadCommand.IsExecuting,
		                                                    static (searching, uploading) => !searching && !uploading)
		                                     .DistinctUntilChanged()
		                                     .ToProperty(this, static mwvm => mwvm.IsInputEnabled)
		                                     .DisposeWith(Disposables);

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
		                     .CombineLatest(m_isNotBusy, static (inpCb, notBusy) => inpCb && notBusy)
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
		             ThrownExceptions(HashItemCommand, "Perceptual Hash"),
		             ThrownExceptions(GalleryDLItemCommand, "gallery-dl"),
		             ThrownExceptions(ReloadCommand, "Reload")
		      )
		      .Subscribe(OnCommandError)
		      .DisposeWith(Disposables);

		/* Auto-search once uploaded */

		UploadCommand.Where(uploaded => uploaded && Config.AutoSearch)
		             .InvokeCommand(SearchCommand)
		             .DisposeWith(Disposables);

		/* Initial query from the command line */

		if (options.Query is { } query) {
			Input = query;
		}

	}

#region Commands

	[ReactiveCommand(CanExecute = nameof(m_canUpload))]
	private async Task<bool> UploadAsync()
	{
		ErrorMessage = null;

		var inputTrim = Input?.Trim('\"');
		Query = await SearchQuery.FromSourceAsync(inputTrim);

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

		m_client = new SearchClient(Config, m_cookies);

		try {
			var searchTask = m_client.RunSearchAsync(Query, token);

			// RunSearchAsync opens the channel synchronously, before its first await
			var reader = m_client.ResultChannel.Reader;
			var writer = m_client.ResultChannel.Writer;

			// Release the reader if the search fails before completing the channel
			_ = searchTask.ContinueWith(static (_, state) => ((ChannelWriter<SearchResult>) state!).TryComplete(),
			                            writer, TaskScheduler.Default);

			int c = 0;

			while (await reader.WaitToReadAsync(token)) {
				var res = await reader.ReadAsync(token);

				// Don't add results from a search that was cancelled/cleared in the meantime
				token.ThrowIfCancellationRequested();

				foreach (var item in res.Results) {
					Items.Add(new ResultNode(item));
				}

				// Engines are loaded asynchronously, but always before the first result
				Progress = (++c / (double) m_client.Engines.Count) * 100d;
			}

			await searchTask;
		}
		catch (OperationCanceledException) {
			// Cancelled by the user
		}
	}

	[ReactiveCommand(CanExecute = nameof(m_notSearching))]
	private async Task CancelAsync()
	{
		await m_superCts.CancelAsync();
		m_superCts.Dispose();
		m_superCts = new CancellationTokenSource();
	}

	[ReactiveCommand(CanExecute = nameof(m_notSearching))]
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

	[ReactiveCommand(CanExecute = nameof(m_notSearching))]
	private async Task ReloadAsync()
	{
		await CancelAsync();

		/*Items.Clear();
		Input        = null;*/

		m_client?.Dispose();

		m_client                  = new SearchClient(Config, m_cookies);
		m_client.ReapplyConfigSet = true;

		m_inputBlacklist.Clear();
	}

	[ReactiveCommand(CanExecute = nameof(m_canOpenItem))]
	private void OpenItem()
	{
		if (SelectedItem?.Url is { } url) {
			ResultUtilities.OpenResult(url);
		}
	}

	private async Task ScanItemInternal(IResultItem? item, ImageScanner scanner, CancellationToken token)
	{
		if (item is not IScannableItem scannable || scannable is { HasScannedItems: true }) {
			return;
		}

		var ch = Channel.CreateUnbounded<ScannedResultItem>(new UnboundedChannelOptions
		{
			SingleWriter = true,
		});

		var task = scanner.ScanAsync(scannable, ch.Writer, token);
		var node = FindNode(scannable);

		while (await ch.Reader.WaitToReadAsync(token)) {
			if (ch.Reader.TryRead(out var scnItem)) {
				scannable.ScannedItems.Add(scnItem);

				// scannable.TryCalculateSimilarity(Query);
				await HashItemAsync(scnItem);
				AddChild(node, scnItem);
			}
		}

		await task;
	}

	[ReactiveCommand(CanExecute = nameof(m_canScan))]
	private Task ScanItemAsync(IResultItem? item)
	{
		return ScanItemInternal(item, m_scanner, m_scanCts.Token);
	}

	[ReactiveCommand(CanExecute = nameof(m_canGalleryDL))]
	private Task GalleryDLItemAsync(IResultItem? item)
	{
		var gdlTask = ScanItemInternal(item, m_gdlSCanner, m_gdlCts.Token);

		// Release the reader if gallery-dl fails or is cancelled without completing the writer
		/*_ = gdlTask.ContinueWith(static (_, state) => ((ChannelWriter<Url>) state!).TryComplete(),
		                         ch.Writer, TaskScheduler.Default);*/
		return gdlTask;
	}

	[ReactiveCommand]
	private async Task HashItemAsync(IResultItem? item)
	{
		if (item is ScannedResultItem { HasPerceptualHash: false } scnItem) {
			await Task.Run(scnItem.CalculateHash);
		}

		// SearchResultItem/ScannedResultItem raise PropertyChanged for Similarity/Hash themselves

		if (item is { HasPerceptualHash: true, /*HasSimilarity: false*/ }) {
			item.TryCalculateSimilarity(Query);
		}

	}

#endregion

	/// <returns>The node displaying <paramref name="item"/>, or <c>null</c> if it is not in the results tree</returns>
	private ResultNode? FindNode(IResultItem item)
	{
		// Prefer the selected node (the usual command target) before searching the tree
		if (ReferenceEquals(SelectedNode?.Item, item)) {
			return SelectedNode;
		}

		foreach (var root in Items) {
			if (ReferenceEquals(root.Item, item)) {
				return root;
			}

			foreach (var child in root.Children) {
				if (ReferenceEquals(child.Item, item)) {
					return child;
				}
			}
		}

		return null;
	}

	/// <summary>
	/// Nests <paramref name="child"/> under <paramref name="parent"/>, expanding it when the first child arrives.
	/// </summary>
	private static void AddChild(ResultNode? parent, IResultItem child)
	{
		if (parent is null) {
			// Parent was removed (e.g. results cleared) while scanning
			return;
		}

		parent.Children.Add(new ResultNode(child));

		if (parent.Children.Count == 1) {
			parent.IsExpanded = true;
		}
	}


	private bool IsValidInput(string? x)
	{
		return !String.IsNullOrWhiteSpace(x) && !m_inputBlacklist.Contains(x) && AllocImage.IsValidSourceType(x);
	}

	/// <returns><see cref="AllocImageLoader"/> key for <paramref name="item"/>'s image, falling back to the query image</returns>
	private string? GetImage(IResultItem item)
	{
		// Use query image if item does not have an image
		if (item is not IAllocImageView<IAllocImage> { AllocImage: { HasSource: true } allocImg }) {
			return Query is { AllocImage: { HasSource: true } queryAlloc }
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