using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Flurl.Http;
using Microsoft.Extensions.Logging;
using Novus;
using SmartImage.Lib.Engines;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Internal;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.Results;

#pragma warning disable CS0162, CS2255, CA1822
namespace SmartImage.Lib;

public sealed class SearchClient : IDisposable /*ISearchConfigReceiver*/
{

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(SearchClient));

	private readonly CookiesSource m_cookies;

	public SearchConfig Config { get; private set; }

	public bool IsComplete { get; private set; }

	public List<BaseSearchEngine> Engines { get; private set; }

	/// <summary>
	/// Toggle to <see cref="LoadEnginesAsync"/> regardless of <see cref="ConfigApplied"/> after which <see cref="ReapplyConfigSet"/> value is toggled
	/// </summary>
	public bool ReapplyConfigSet { get; set; }

	public bool ConfigApplied { get; private set; }

	public bool IsRunning { get; private set; }

	/// <param name="cfg">Search config</param>
	/// <param name="cookies">Shared cookie store; if <c>null</c>, a store private to this client is used</param>
	public SearchClient(SearchConfig cfg, [CBN] CookiesSource cookies = null)
	{
		m_cookies     = cookies ?? new CookiesSource();
		Config        = cfg;
		ConfigApplied = false;
		IsRunning     = false;
		Engines       = [];
	}

	public Channel<SearchResult> ResultChannel { get; private set; }

	[ModuleInitializer]
	public static void Init()
	{
		s_logger.LogInformation("Init");
		Global.Setup();

		FlurlHttp.Clients.WithDefaults(static b =>
		{
			b.WithSettings(static s =>
			{
				s.Redirects.Enabled                    = true;
				s.Redirects.AllowSecureToInsecure      = true;
				s.Redirects.ForwardAuthorizationHeader = true;
				s.Redirects.MaxAutoRedirects           = 20;
			});
		});
	}


	public void OpenChannel()
	{
		var ok = ResultChannel?.Writer.TryComplete();

		ResultChannel = Channel.CreateUnbounded<SearchResult>(new UnboundedChannelOptions
		{
			SingleWriter = true,
		});

		s_logger.LogInformation("Opened channel | complete: {Ok}", ok);
	}

	/// <summary>
	/// Runs a search of <paramref name="query"/>.
	/// </summary>
	/// <param name="query">Search query</param>
	/// <param name="token">Cancellation token passed to <see cref="BaseSearchEngine.GetResultAsync"/></param>
	public async Task<bool> RunSearchAsync(SearchQuery query, CancellationToken token = default)
	{
		if (!query.IsUploaded) {
			throw new ArgumentException("Query was not uploaded", nameof(query));
		}

		if (ResultChannel == null || (IsComplete && !IsRunning)) {
			// todo: throw?
			OpenChannel();
		}

		IsRunning = true;

		SearchResult[] results;

		try {
			if (!ConfigApplied || ReapplyConfigSet) {
				Engines          = await LoadEnginesAsync(Config, token);
				ConfigApplied    = true;
				ReapplyConfigSet = false;
			}

			var tasks = GetSearchTasks(query, token);
			results = await Task.WhenAll(tasks);
		}
		finally {
			// Always complete the channel, even on cancellation/failure, so that
			// readers are released and the next search opens a fresh channel
			CompleteSearchAsync();
		}

		s_logger.LogTrace("Results: {Res}", results.Length);

		if (Config.PriorityEngines == SearchEngineOptions.Auto) {
			var best = ResultUtilities.GetBest(results);

			if (best != null) {
				s_logger.LogInformation("Best: {Sr}", best.Url);
				ResultUtilities.OpenResult(best.Url);
			}
		}

		return true;
	}

	private async ValueTask<List<BaseSearchEngine>> LoadEnginesAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		s_logger.LogTrace("Loading engines");

		Config = cfg;

		foreach (var engine in Engines) {
			engine?.Dispose();
		}

		Engines.Clear();

		CookiesSource cookies = null;

		if (Config.ReadCookies) {
			await m_cookies.LoadAsync(CookiesSourceType.Firefox, ct);
			cookies = m_cookies;
		}

		var selEngines = BaseSearchEngine.GetSelectedEngines(Config, cookies).ToList();

		var ok = false;

		foreach (BaseSearchEngine engine in selEngines) {
			var engOk = await engine.ApplyConfigAsync(Config, ct);
			s_logger.LogTrace("Applying config to {Engine} -> {Ok}", engine.Name, engOk);
			ok |= engOk;
		}

		s_logger.LogDebug("Loaded engines");

		return selEngines;
	}

	private void CompleteSearchAsync()
	{
		ResultChannel?.Writer.TryComplete();
		IsRunning  = false;
		IsComplete = true;
	}


	private void ProcessResult(SearchResult result)
	{
		// OnResultComplete?.Invoke(this, result);

		if (!ResultChannel.Writer.TryWrite(result)) {
			s_logger.LogWarning("Could not write {Result}", result);
		}

		if (Config.PriorityEngines.HasFlag(result.Engine.Option)) {
			var url = Config.OpenRaw ? result.RawUrl : result.GetBestResult()?.Url;

			ResultUtilities.OpenResult(url);
		}

	}

	public IEnumerable<Task<SearchResult>> GetSearchTasks(SearchQuery query, CancellationToken token)
	{
		return Engines.Select(e =>
		{
			var res = e.GetResultAsync(query, ct: token).ContinueWith((c, tk) =>
			{
				var sr = c.Result;

				ProcessResult(sr);
				return sr;
			}, TaskContinuationOptions.OnlyOnRanToCompletion, token);

			return res;
		});
	}

	public void Dispose()
	{
		s_logger.LogDebug("Client: disposing {Cfg}", Config);

		foreach (BaseSearchEngine engine in Engines) {
			engine.Dispose();
		}

		Engines = [];


		ConfigApplied    = false;
		ReapplyConfigSet = false;
		CompleteSearchAsync();
	}

}