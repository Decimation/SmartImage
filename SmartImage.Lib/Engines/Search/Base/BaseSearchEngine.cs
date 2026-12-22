// Author: Deci | Project: SmartImage.Lib | Name: BaseSearchEngine.cs
// Date: 2024/06/06 @ 14:06:00


using Flurl.Http;
using Flurl.Http.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using SmartImage.Lib.Cookies;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Engines.Results.Enums;
using SmartImage.Lib.Engines.Search.Other;
using SmartImage.Lib.Model;
using SmartImage.Lib.Utilities;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using SmartImage.Lib;
using SmartImage.Lib.Hydrus;
using SmartImage.Shared;
using SmartImage.Lib;
using SmartImage.Lib.Hydrus;
using SmartImage.Shared;

#region Friend assemblies

[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_TEST)]
[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_UI)]

#endregion

namespace SmartImage.Lib.Engines.Search.Base;

#pragma warning disable CA1822

public interface IClient : IName
{

	IFlurlClient Client { get; }

	void ConfigureClient(IFlurlClientBuilder builder);

	protected internal static void ConfigureClient2(IClient cl, IFlurlClientBuilder builder)
	{
		builder.Headers.AddOrReplace(HeaderNames.UserAgent, R1.UserAgent1);

		// builder.Settings.JsonSerializer = new DefaultJsonSerializer();

		builder.Settings.AllowedHttpStatusRange = "*";
		builder.Settings.HttpVersion            = "2.0";

		if (cl is ITimeout t) {
			builder.WithTimeout(t.Timeout);
		}

		// builder.AddMiddleware(static () => new HttpLoggingHandler(_logger));
	}

}

public abstract class BaseSearchEngine : INamedEnumOption<SearchEngineOptions>, IDisposable, IEquatable<BaseSearchEngine>, IUrl, IMaxLength, ITimeout,
                                         ISearchConfigReceiver, IClient
{

	protected static readonly ILogger Logger = AppSupport.Factory.CreateLogger(nameof(BaseSearchEngine));

	public IFlurlClient Client => FlurlHttp.Clients.GetOrAdd(Name, null, ConfigureClient);

	/// <summary>
	/// Base URI
	/// </summary>
	public virtual Url Url { get; }

	public virtual string Name => Option.ToString();

	public abstract SearchEngineOptions Option { get; }

	[JI]
	public TimeSpan Timeout { get; protected set; }

	[JI]
	public long? MaxLength { get; protected init; }

	protected BaseSearchEngine([NN] Url url)
	{
		Url       = url;
		Timeout   = TimeSpan.FromSeconds(30);
		MaxLength = null;
	}


	/*
	 * IDEA: DI ideas
	 * ← Engine instances ← static BaseSearchEngine fn ← SearchConfig
	 */


	public virtual Task<SearchResult> GetResultAsync(SearchQuery query, CancellationToken ct = default)
	{
		var b = VerifyQuery(query);

		var srs = b ? SearchResponseFlags.None : SearchResponseFlags.IllegalInput;

		var res = GetRawResult(query);
		res.ResponseFlags = srs;

		Logger.LogInformation("{Engine} with {Query} returned {Status}", Name, query, res.ResponseFlags);

		return Task.FromResult(res);
	}

	protected virtual SearchResult GetRawResult(SearchQuery query)
	{
		var rawUrl = GetRawUrl(query);

		var res = new SearchResult(this, rawUrl);

		return res;
	}

	protected virtual Url GetRawUrl(SearchQuery query)
	{
		if (!query.IsUploaded) {
			throw new ArgumentException("Query was not uploaded", nameof(query));
		}

		Url u = Url + query.Upload;

		return u;
	}

	public virtual bool VerifyQuery(SearchQuery q)
	{
		bool b = true;

		if (MaxLength.HasValue) {
			b = q.AllocImage.Length <= MaxLength;
		}

		return b;
	}


	public virtual void ConfigureClient(IFlurlClientBuilder builder)
	{
		IClient.ConfigureClient2(this, builder);

		builder.OnError(f =>
		{
			//
			Logger.LogError(f.Exception, "[{Eng}] | Error: {Req}", Name, f.Request);
		});

	}

	public virtual ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		try {
			if (this is ICookiesReceiver receiver) {
				Logger.LogTrace("Applying cookies to {Engine}", Name);
				receiver.CookiesSource = cfg.GetCookiesSource();
			}

			return ValueTask.FromResult(true);
		}
		catch (Exception exception) {
			return ValueTask.FromException<bool>(exception);
		}
	}

	public static IEnumerable<BaseSearchEngine> GetSelectedEngines(SearchConfig cfg) => GetSelectedEngines(cfg.SearchEngines, cfg);

	///<remarks>All bits matching <see cref="SearchEngineOptions.Obsolete"/> are stripped</remarks>
	public static IEnumerable<BaseSearchEngine> GetSelectedEngines(SearchEngineOptions options, SearchConfig cfg = null)
	{
		// idea: add SearchConfig parameter for DI
		options &= ~SearchEngineOptions.Obsolete;

		if (options.HasFlag(SearchEngineOptions.SauceNao))
			yield return new SauceNaoEngine(cfg?.SauceNaoKey);

		if (options.HasFlag(SearchEngineOptions.ImgOps))
			yield return new ImgOpsEngine();

		if (options.HasFlag(SearchEngineOptions.GoogleImages))
			yield return new GoogleImagesEngine();

		if (options.HasFlag(SearchEngineOptions.TinEye))
			yield return new TinEyeEngine();

		if (options.HasFlag(SearchEngineOptions.Iqdb))
			yield return new IqdbEngine();

		if (options.HasFlag(SearchEngineOptions.TraceMoe))
			yield return new TraceMoeEngine();

		if (options.HasFlag(SearchEngineOptions.KarmaDecay))
			yield return new KarmaDecayEngine();

		if (options.HasFlag(SearchEngineOptions.Yandex))
			yield return new YandexEngine();

		if (options.HasFlag(SearchEngineOptions.Bing))
			yield return new BingEngine();

		if (options.HasFlag(SearchEngineOptions.Ascii2D))
			yield return new Ascii2DEngine();

		if (options.HasFlag(SearchEngineOptions.RepostSleuth))
			yield return new RepostSleuthEngine();

		if (options.HasFlag(SearchEngineOptions.EHentai))
			yield return new EHentaiEngine();

		if (options.HasFlag(SearchEngineOptions.ArchiveMoe))
			yield return new ArchiveMoeEngine();

		if (options.HasFlag(SearchEngineOptions.Iqdb3D))
			yield return new Iqdb3DEngine();

		if (options.HasFlag(SearchEngineOptions.Fluffle))
			yield return new FluffleEngine();

		if (options.HasFlag(SearchEngineOptions.GoogleLens))
			yield return new GoogleLensEngine();

		if (options.HasFlag(SearchEngineOptions.Hydrus))
			yield return new HydrusEngine(new HydrusClient(cfg?.HydrusApiUrl, cfg?.HydrusKey));
	}

	public override string ToString()
	{
		return $"{Name}: {Url} {Timeout}";
	}


	public override bool Equals(object obj)
	{
		if (obj is null) {
			return false;
		}

		if (ReferenceEquals(this, obj)) {
			return true;
		}

		if (obj.GetType() != GetType()) {
			return false;
		}

		return Equals((BaseSearchEngine) obj);
	}

	public bool Equals(BaseSearchEngine other)
	{
		if (ReferenceEquals(this, other)) {
			return true;
		}

		if (other is null) {
			return false;
		}

		return Option == other.Option;
	}

	/// <inheritdoc />
	public override int GetHashCode()
	{
		return (Name != null ? Name.GetHashCode() : 0);
	}

	public virtual void Dispose()
	{
		Logger.LogDebug("Disposing engine {Name}", Name);
	}

	public static bool operator ==([CBN] BaseSearchEngine left, [CBN] BaseSearchEngine right)
		=> Equals(left, right);

	public static bool operator !=([CBN] BaseSearchEngine left, [CBN] BaseSearchEngine right)
		=> !Equals(left, right);

}