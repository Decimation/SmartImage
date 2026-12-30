// Author: Deci | Project: SmartImage.Lib | Name: EHentaiEngine.cs
// Date: 2024/06/06 @ 14:06:00

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using AngleSharp.XPath;
using Flurl;
using Flurl.Http;
using Flurl.Http.Content;
using Kantan.Net.Utilities;
using Kantan.Net.Web;
using Kantan.Text;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp.ColorSpaces;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.Results;
using System.Diagnostics;

namespace SmartImage.Lib.Engines.Search;

/// <summary>
///     <see cref="SearchEngineOptions.EHentai" />
/// </summary>
/// <remarks>Handles both ExHentai and E-Hentai</remarks>
public sealed class EHentaiEngine : WebSearchEngine<EhResult, IList<INode>>, ICookiesReceiver, ISearchConfigReceiver
{

	public ICookiesSource CookiesSource { get; set; }

	public CookieJar Jar { get; }

	public override SearchEngineOptions Option => SearchEngineOptions.EHentai;

	public EHentaiResultsView ResultsView
	{
		get;
		set
		{
			if (!s_viewParseFuncs.Keys.Contains(value)) {
				throw new NotImplementedException($"View {value} not implemented");
			}

			field = value;
		}
	}

#region

	public override Url Url => UseExHentai && IsLoggedIn ? ExHentaiBase : EHentaiBase;

	private Url LookupUrl => UseExHentai && IsLoggedIn ? ExHentaiLookup : EHentaiLookup;

	public bool IsLoggedIn { get; private set; }

	public bool UseExHentai { get; set; }

#endregion

#region

#region

	public static readonly Url EHentaiBase = "https://e-hentai.org/";

	private const string FAVORITES = "favorites.php";

	public static readonly Url EHentaiIndex  = "https://forums.e-hentai.org/index.php";
	public static readonly Url EHentaiLookup = "https://upld.e-hentai.org/image_lookup.php";

	private const string HOST_EH = ".e-hentai.org";

#endregion

#region

	public static readonly Url ExHentaiBase   = "https://exhentai.org/";
	public static readonly Url ExHentaiLookup = "https://upld.exhentai.org/upld/image_lookup.php";

	private const string HOST_EX = ".exhentai.org";

#endregion

#endregion


	public EHentaiEngine(bool useExHentai = true, [CBN] ICookiesSource cookiesSrc = null) : base(EHentaiBase)
	{
		IsLoggedIn    = false;
		UseExHentai   = useExHentai;
		Jar           = new CookieJar();
		CookiesSource = cookiesSrc ?? new ListCookiesSource();
		ResultsView   = DEFAULT_VIEW;
	}

	public const EHentaiResultsView DEFAULT_VIEW = EHentaiResultsView.Compact;

	// NOTE: a separate HttpClient is used for EHentai because of special network requests and other unique requirements...

	protected override async Task<IDocument> GetSourceAsync(SearchResult sr, SearchQuery query, CancellationToken token = default)
	{
		const string SFILE_NAME_DEFAULT = "a.jpg";

		string fileName;
		string filePath = null;

		if (query.AllocImage.HasLocalFilePath) {
			filePath = query.AllocImage.LocalFilePath;
			fileName = Path.GetFileName(filePath);

		}
		else {
			fileName = SFILE_NAME_DEFAULT;
			var ok = query.AllocImage.TryWriteOrGetFile(fileName);

			if (ok) {
				filePath = query.AllocImage.LocalFilePath;
			}
			else {
				Debugger.Break();
			}
		}

		if (filePath != null) {
			m_logger.LogTrace("Allocated {Path}", filePath);
		}

		var viewCh = s_viewQueryParam[ResultsView];

		var data = new MultipartFormDataContent
		{
			{ new FileContent(filePath), "sfile", fileName },

			// { new StreamContent((Stream) query.Uni.Stream), "sfile", "a.jpg" },
			new StringContent("fs_similar"),
			new StringContent("fs_covers"),
			new StringContent("fs_exp"),
			new StringContent("fs_sfile"),
			{
				new StringContent($"dm_{viewCh}"), "inline_set"
			}
		};


		var req = new FlurlRequest(LookupUrl)
		{
			CookieJar = Jar,
			Verb      = HttpMethod.Post,
			Content   = data,
			Headers =
			{
				{ "User-Agent", R1.UserAgent1 }
			}
		};

		using var flurlRes = await Client.SendAsync(req, cancellationToken: token).ConfigureAwait(false);
		using var httpRes  = flurlRes.ResponseMessage;

		sr.RawUrl = httpRes.RequestMessage.RequestUri;
		var old = sr.Results.Find(static r => r is SearchResultItem { IsRaw: true });

		if (old is SearchResultItem { } oldAsSri) {
			oldAsSri.Url = sr.RawUrl;
		}

		Debug.Assert(old == sr.Results[0]);

		var content = await httpRes.Content.ReadAsStringAsync(token).ConfigureAwait(false);

		if (content.Contains("Please wait a bit longer between each file search.")) {
			// Debug.WriteLine("cooldown", Name);
			sr.ResponseFlags = SearchResponseFlags.Cooldown;

			return null;
		}

		var parser = new HtmlParser();
		return await parser.ParseDocumentAsync(content, token).ConfigureAwait(false);
	}

	public override async Task<SearchResult> GetResultAsync(SearchQuery query, CancellationToken ct = default)
	{
		var res = await base.GetResultAsync(query, ct);

		IDocument src = default;

		if (res.ResponseFlags == SearchResponseFlags.IllegalInput) {
			goto ret;
		}

		src = await GetSourceAsync(res, query: query, token: ct);

		if (!ValidateSource(src)) {
			goto ret;
		}

		var data  = await ParseSourceToData(src);
		var items = await ParseDataToItems(data, res);

		if (items is IEnumerable<IResultItem> { } items2) {
			res.Results.AddRange(items2);
		}
		else {
			Debugger.Break();
		}


		res.ResponseFlags = SearchResponseFlags.Success;

	ret:

		if (src is IDisposable di) {
			di.Dispose();
		}

		// _logger.LogDebug("Disposing {Name} doc", Name);
		return res;
	}

	protected override ValueTask<IList<INode>> ParseSourceToData(IDocument src)
	{
		/*INode selectedVm = GetResultsView(src);

		if (!s_viewParseFuncs.Keys.Contains(ResultsView)) {
			m_logger.LogWarning("Eh view mode {Vm} not implemented; setting to {Vm2}", ResultsView, DEFAULT_VIEW);
			using var res = await SetResultsViewMode(DEFAULT_VIEW);
			src.Dispose();
			using var stream = await res.GetStreamAsync();

			HtmlParser parser = new HtmlParser();
			src = await parser.ParseDocumentAsync(stream);

		}*/

		var images = src.Images;

		List<INode> array;

		if (ResultsView == EHentaiResultsView.Compact) {
			array = src.Body.SelectNodes(Serialization.S_EHentai_CompactView);

			// Index 0 is table header
			if (array.Count != 0) {
				array = array[1..];
			}
		}
		else if (ResultsView == EHentaiResultsView.Extended) {
			array = src.Body.SelectNodes(Serialization.S_EHentai_ExtendedView2);
		}
		else {
			array = [];
		}


		return ValueTask.FromResult((IList<INode>) array);
	}

	private EHentaiResultsView GetResultsView(IDocument src)
	{
		var selected   = src.Body.SelectNodes("//option[@selected='selected']");
		var selectedVm = selected[0];

		// var viewModes  = selected[0].Parent.ChildNodes;

		if (selectedVm is { TextContent: { } tc } && Enum.TryParse<EHentaiResultsView>(tc, out var viewMode)) {
			m_logger.LogTrace("Detected Eh view mode: {Vm} -> {Vm2}", viewMode, ResultsView);

			// ResultsView = viewMode;
			return viewMode;
		}

		return default;
	}

	protected override ValueTask<IEnumerable<EhResult>> ParseDataToItems(IList<INode> source, SearchResult r)
	{
		var parseFn = s_viewParseFuncs[ResultsView];

		return ValueTask.FromResult(source.Select(node => parseFn(node, r)));
	}


	/*
	 * https://gitlab.com/NekoInverter/EhViewer/-/tree/master/app/src/main/java/com/hippo/ehviewer/client
	 * https://gitlab.com/NekoInverter/EhViewer/-/tree/master/app/src/main/java/com/hippo/ehviewer
	 * https://gitlab.com/NekoInverter/EhViewer/-/blob/master/app/src/main/java/com/hippo/ehviewer/client/EhUrl.java
	 * https://gitlab.com/NekoInverter/EhViewer/-/blob/master/app/src/main/java/com/hippo/ehviewer/client/EhEngine.java
	 * https://gitlab.com/NekoInverter/EhViewer/-/blob/master/app/src/main/java/com/hippo/ehviewer/EhApplication.java
	 * https://gitlab.com/NekoInverter/EhViewer/-/blob/master/app/src/main/java/com/hippo/ehviewer/client/data/ListUrlBuilder.java
	 * https://gitlab.com/NekoInverter/EhViewer/-/blob/master/app/src/main/java/com/hippo/ehviewer/client/EhCookieStore.java
	 *
	 * https://github.com/jiangtian616/JHenTai/blob/master/lib/src/network/eh_cookie_manager.dart
	 * https://github.com/Ehviewer-Overhauled/Ehviewer/issues/873
	 */

	private async ValueTask<IFlurlResponse> SetResultsViewMode(EHentaiResultsView view)
	{
		//inline_set=dm_e

		var viewCh = s_viewQueryParam[view];

		var req = await Client.Request(Url, FAVORITES).SetQueryParams(new
		{
			inline_set = $"dm_{viewCh}"
		}).WithCookies(Jar).GetAsync();

		return req;
	}

	private static readonly Dictionary<EHentaiResultsView, Func<INode, SearchResult, EhResult>> s_viewParseFuncs = new()
	{
		[EHentaiResultsView.Compact]  = EhResult.Parse,
		[EHentaiResultsView.Extended] = EhResult.ParseExtendedView,
	};

	private static readonly Dictionary<EHentaiResultsView, string> s_viewQueryParam = new()
	{
		/*
		 * m
		 * p
		 * l
		 * e
		 * t
		 */

		{ EHentaiResultsView.Minimal, "m" },
		{ EHentaiResultsView.MinimalPlus, "p" },
		{ EHentaiResultsView.Compact, "l" },
		{ EHentaiResultsView.Extended, "e" },
		{ EHentaiResultsView.Thumbnail, "t" },
	};

	public override async ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		var ok = await base.ApplyConfigAsync(cfg, ct);

		var cs = await CookiesSource.GetOrLoadCookiesAsync(ct);

		foreach (ICookie cookie in cs) {
			string originUrl = null;

			if (cookie is FirefoxCookie ff) {

				if (ff.Host.Contains(HOST_EX)) {
					originUrl = ExHentaiBase;
				}
				else if (ff.Host.Contains(HOST_EH)) {
					originUrl = EHentaiBase;

				}

			}

			if (!String.IsNullOrWhiteSpace(originUrl)) {
				var asCookie = cookie.AsFlurlCookie(originUrl);
				Jar.AddOrReplace(asCookie);

			}
		}

		ok |= await LoginAsync();

		return ok;
	}

#region

	public Task<IFlurlResponse> GetSessionAsync()
	{

		var res = Client.Request(Url)
		                .WithCookies(Jar)
		                .WithTimeout(Timeout)
		                .WithAutoRedirect(true)
		                .GetAsync();

		return res;
	}

	public async ValueTask<bool> LoginAsync(string username, string password)
	{

		var content = new MultipartFormDataContent
		{
			{ new StringContent("1"), "CookieDate" },
			{ new StringContent("d"), "b" },
			{ new StringContent("1-6"), "bt" },
			{ new StringContent(username), "UserName" },
			{ new StringContent(password), "PassWord" },
			{ new StringContent("Login!"), "ipb_login_submit" }
		};

		var response = await EHentaiIndex.SetQueryParams(new
		                                 {
			                                 act  = "Login",
			                                 CODE = 01
		                                 }).WithHeaders(new
		                                 {
			                                 User_Agent = R1.UserAgent1
		                                 })
		                                 .WithCookies(out var cj)
		                                 .PostAsync(content).ConfigureAwait(false);

		foreach (var fc in response.Cookies) {
			Jar.AddOrReplace(fc);
		}

		return await LoginAsync().ConfigureAwait(false);
	}

	public async ValueTask<bool> LoginAsync()
	{

		var res2 = await GetSessionAsync().ConfigureAwait(false);

		return IsLoggedIn = res2.ResponseMessage.IsSuccessStatusCode;
	}

#endregion


	public override void Dispose()
	{
		base.Dispose();

		// m_client.Dispose();
		// m_clientHandler.Dispose();
		Jar.Clear();

		IsLoggedIn = false;
	}

}

public enum EHentaiResultsView
{

	None = 0,
	Minimal,
	MinimalPlus,
	Compact,
	Extended,
	Thumbnail

}

public sealed record EhResult : SearchResultItem, IParseableResultItem<EhResult, INode>
{

	public string TypeString { get; private set; }

	public string Pages { get; private set; }

	public string Author { get; private set; }

	public string AuthorUrl { get; private set; }

	public Dictionary<string, IList<string>> Tags { get; }

	private EhResult(SearchResult r) : base(r)
	{
		Tags = [];
	}

	/// <remarks>Parses using <see cref="EHentaiResultsView.Extended"/></remarks>
	public static EhResult ParseExtendedView(INode n, SearchResult sr)
	{
		//.itg > tbody > tr
		var eh      = new EhResult(sr);
		var docNode = n as IHtmlElement;

		var td   = docNode.QuerySelectorAll("td");
		var gl1e = td[0];

		var page = gl1e.ChildNodes[0].ChildNodes[0];
		eh.Url = page.TryGetAttribute("href");
		var thumb = page.ChildNodes[0].TryGetAttribute("src");
		eh.Thumbnail = thumb;

		var gl2e = td[1];
		var gl3e = gl2e.ChildNodes[0].ChildNodes[0];

		var type = gl3e.ChildNodes[0].TextContent;
		var date = DateTime.Parse(gl3e.ChildNodes[1].TextContent);
		eh.TypeString = type;
		eh.Time       = date;

		// rating
		var gl3eAuthor = gl3e.ChildNodes[3];
		eh.AuthorUrl = gl3eAuthor.ChildNodes[0].TryGetAttribute("href");
		eh.Author    = gl3eAuthor.TextContent;
		eh.Pages     = gl3e.ChildNodes[4].TextContent;

		var gl4e_glname = gl2e.GetElementsByClassName("gl4e glname")[0];
		eh.Title = gl4e_glname.ChildNodes[0].TextContent;
		var tags = (gl4e_glname.ChildNodes[1] as IHtmlElement).QuerySelectorAll("td");

		return eh;
	}

	/* DOC [DOCUMENT VIEW]
	 * Posted
	 * Parent
	 * Visible
	 * Language
	 * File Size
	 * Length
	 * Favorited
	 * Rating
	 * Average
	 * [TAGS]
	 */

	/// <remarks>Parses using <see cref="EHentaiResultsView.Compact"/></remarks>
	public static EhResult Parse(INode n, SearchResult sr)
	{
		// ReSharper disable InconsistentNaming
		var eh = new EhResult(sr);

		var tre         = (IHtmlTableRowElement) n;
		var gl1c_glcat  = tre.Cells[0];
		var gl2c        = tre.Cells[1];
		var gl3c_glname = tre.Cells[2];
		var gl4c_glhide = tre.Cells[3];
		var gl1c        = gl1c_glcat;

		// var gl1c = n.ChildNodes.FirstOrDefaultElementByClassName("gl1c");

		if (gl1c is { FirstChild: { } t1 }) {
			eh.TypeString = t1.TextContent;
		}

		var img = n.ChildNodes.QuerySelector("img");

		if (img is IHtmlImageElement { } ie) {
			eh.Thumbnail = ie.Source;
			eh.Title     = ie.Title;
		}

		// var gl2c = n.ChildNodes.FirstOrDefaultElementByClassName("gl2c");

		if (gl2c is { }) {
			var cn = gl2c.RecurseChildren(1, 4);
			/*var glthumb   = gl2c.ChildNodes.FirstOrDefaultElementByClassName("glthumb");
			var glthumbCn = glthumb?.ChildNodes;

			if (glthumbCn is { Length: > 0 } && glthumbCn[0].ChildNodes is { Length: > 0 } cn0) {
				eh.Thumbnail = cn0[0].TryGetAttribute("src");
				eh.Title     = cn0[0].TryGetAttribute("Title");

			}*/

			// var cn = gl2c.ChildNodes[1].ChildNodes[1].ChildNodes[1].ChildNodes[1];

			if (cn is { } div) {
				eh.Pages = div.TextContent;
			}
		}

		var gl3c = n.ChildNodes.FirstOrDefaultElementByClassName("gl3c glname");

		if (gl3c is { }) {
			if (gl3c.FirstChild is { } f) {
				eh.Url = f.TryGetAttribute(Serialization.Atr_href);

				if (f.FirstChild is { } ff) {
					eh.Title = ff.TextContent;
				}

				if (f.ChildNodes[1] is { ChildNodes: { Length: > 0 } cn } f2) {
					var tagValuesRaw = cn.Select(static c => c.TryGetAttribute("title"));

					foreach (string s in tagValuesRaw) {
						if (s is not { }) {
							continue;
						}

						var split = s.Split(':');
						var tag   = split[0];
						var val   = split[1];

						if (eh.Tags.TryGetValue(tag, out IList<string> value)) {
							value.Add(val);
						}
						else {
							eh.Tags.TryAdd(tag, [val]);

						}
					}
				}
			}
		}

		var gl4c = n.ChildNodes.FirstOrDefaultElementByClassName("gl4c glhide");

		if (gl4c is { }) {
			if (gl4c.ChildNodes[0] is { FirstChild: { } div1 } div1Outer) {
				eh.AuthorUrl = div1.TryGetAttribute(Serialization.Atr_href);
				eh.Author    = div1Outer.TextContent ?? div1.TextContent;
			}

			if (gl4c.ChildNodes[1] is { } div2) {
				eh.Pages ??= div2.TextContent;
			}
		}


		if (eh.Tags.TryGetValue("artist", out var v)) {
			eh.Author = v.FirstOrDefault();
		}

		var sb = eh.Tags.Select(static t => $"{t.Key}: {t.Value.QuickJoin()}").QuickJoin(" | ");

		eh.Description = sb;
		eh.Artist      = eh.Author;

		/*var gl1c        = n.ChildNodes[0];
		var gl2c        = n.ChildNodes[1];
		var ehx_compact = n.ChildNodes[2];
		var gl3c        = n.ChildNodes[3];
		var gl4c        = n.ChildNodes[4];*/

		return eh;

	}

}