// Author: Deci | Project: SmartImage.Lib | Name: BaseSearchEngine.cs
// Date: 2024/06/06 @ 14:06:00


using System.Runtime.CompilerServices;
using Flurl.Http;
using Flurl.Http.Configuration;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Clients;
using SmartImage.Lib.Engines.Search.Other;
using SmartImage.Lib.Hydrus;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.NetData.Utilities;
using SmartImage.Lib.Results;
using SmartImage.Shared;

#pragma warning disable CS0612 // Type or member is obsolete
#pragma warning disable CA1822

#region Friend assemblies

[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_TEST)]
[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_UI)]

#endregion

namespace SmartImage.Lib.Engines.Search.Base;


public abstract class BaseSearchEngine : BaseEngine<SearchEngineOptions>, IEquatable<BaseSearchEngine>, ISearchConfigReceiver
{

	protected BaseSearchEngine([MN] Url url, CookiesSource src = null) : base(url, src) { }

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

		m_logger.LogInformation("{Engine} with {Query} returned {Status}", Name, query, res.ResponseFlags);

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


	public virtual ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		try {

			return ValueTask.FromResult(true);
		}
		catch (Exception exception) {
			return ValueTask.FromException<bool>(exception);
		}
	}

	public static IEnumerable<BaseSearchEngine> GetSelectedEngines(SearchConfig cfg, [CBN] CookiesSource cookies = null)
		=> GetSelectedEngines(cfg.SearchEngines, cfg, cookies);

	///<remarks>All bits matching <see cref="SearchEngineOptions.Obsolete"/> are stripped</remarks>
	public static IEnumerable<BaseSearchEngine> GetSelectedEngines(SearchEngineOptions options, SearchConfig cfg = null,
	                                                               [CBN] CookiesSource cookies = null)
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
			yield return new YandexEngine(cookies);

		if (options.HasFlag(SearchEngineOptions.Bing))
			yield return new BingEngine();

		if (options.HasFlag(SearchEngineOptions.Ascii2D))
			yield return new Ascii2DEngine(cookies);

		if (options.HasFlag(SearchEngineOptions.RepostSleuth))
			yield return new RepostSleuthEngine();

		if (options.HasFlag(SearchEngineOptions.EHentai))
			yield return new EHentaiEngine(cookiesSrc: cookies);

		if (options.HasFlag(SearchEngineOptions.ArchiveMoe))
			yield return new ArchiveMoeEngine();

		if (options.HasFlag(SearchEngineOptions.Iqdb3D))
			yield return new Iqdb3DEngine();

		if (options.HasFlag(SearchEngineOptions.Fluffle))
			yield return new FluffleEngine();

		if (options.HasFlag(SearchEngineOptions.GoogleLens))
			yield return new GoogleLensEngine(cookies);

		if (options.HasFlag(SearchEngineOptions.Hydrus))
			yield return new HydrusEngine(new HydrusClient(cfg?.HydrusApiUrl, cfg?.HydrusKey));
	}

	public override string ToString()
	{
		return $"{Name}: {Url} {Timeout}";
	}


	public static bool operator ==([CBN] BaseSearchEngine left, [CBN] BaseSearchEngine right)
		=> Equals(left, right);

	public static bool operator !=([CBN] BaseSearchEngine left, [CBN] BaseSearchEngine right)
		=> !Equals(left, right);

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

	public override bool Equals(object obj)
	{
		if (obj is null)
			return false;

		if (ReferenceEquals(this, obj))
			return true;

		if (obj.GetType() != GetType())
			return false;

		return Equals((BaseSearchEngine) obj);
	}

	public override int GetHashCode()
	{
		return base.GetHashCode();
	}

}