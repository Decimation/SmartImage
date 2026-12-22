// Author: Deci | Project: SmartImage.Lib | Name: GoogleLens.cs
// Date: 2025/04/15 @ 11:04:23

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Flurl.Http;
using Kantan.Net.Web;
using Microsoft.Extensions.Logging;

using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.Results;

// ReSharper disable UnusedMember.Local
#pragma warning disable IDE0051
namespace SmartImage.Lib.Engines.Search;

public class GoogleLensEngine : WebSearchEngine<GoogleLensItem, IList<INode>>, ICookiesReceiver, ISearchConfigReceiver
{

	// TODO: WIP

	public CookieJar Jar { get; private set; }

	public override string Name => "Google Lens";

	public override SearchEngineOptions Option => SearchEngineOptions.GoogleLens;


	#region

	public const string URL_BASE = "https://www.google.com/";
	public const string URL_LENS = "https://lens.google.com/";

	public override Url Url => URL_LENS;

	#endregion

	public ICookiesSource CookiesSource { get; set; }

	public static readonly string[] SearchTypes = ["all", "products", "visual_matches", "exact_matches"];

	public string HlParam { get; set; } = "en-US";

	public string SearchType { get; set; } = SearchTypes[0];

	public object Headers = new
	{
		User_Agent      = R1.UserAgent1,
		Connection      = "keep-alive",
		Accept_Encoding = "gzip, deflate, br",
		Accept          = "*/*"
	};

	public GoogleLensEngine(ICookiesSource cookiesSrc = null) : base(URL_LENS)
	{
		Jar           = new CookieJar();
		CookiesSource = cookiesSrc ?? new ListCookiesSource();
	}

	// public FlurlCookie Nid { get; set; }


	public override async Task<SearchResult> GetResultAsync(SearchQuery query, CancellationToken ct = default)
	{
		var br = await base.GetResultAsync(query, ct);

		return br;
	}

	protected override ValueTask<IList<INode>> ParseSourceToData(IDocument src)
	{
		var nodes = src.QuerySelectorAll(".LBcIee").OfType<INode>().ToList();
		return ValueTask.FromResult<IList<INode>>(nodes);
	}

	protected override ValueTask<IEnumerable<GoogleLensItem>> ParseDataToItems(IList<INode> source, SearchResult r)
	{
		var buf = new List<GoogleLensItem>(source.Count);

		foreach (INode node in source) {
			buf.Add(GoogleLensItem.Parse(node, r));
		}

		return ValueTask.FromResult<IEnumerable<GoogleLensItem>>(buf);
	}

	private Task<IFlurlResponse> SearchFileAsync(SearchQuery query, CancellationToken token)
	{
		string               endpoint;
		AllocImageFile         uif      = query.AllocImage as AllocImageFile;
		string               filename = uif.LocalFileInfo.Name;
		Task<IFlurlResponse> req;
		endpoint = "v3/upload";

		// filename = "image.jpg";
		// filename = (query.AllocImage is AllocImageFile uif) ? uif.FileInfo.Name : "image.jpg";
		filename = uif.LocalFileInfo.Name;

		req = Client.Request(Url, endpoint)
		            .SetQueryParam("hl", HlParam)
		            .WithTimeout(Timeout)
		            .WithCookies(Jar)

		            // .WithCookie(Nid.Name, Nid.Value)
		            .WithHeaders(Headers)
		            .PostMultipartAsync(bc =>
		            {
			            //
			            bc.AddFile("encoded_image", uif.LocalFilePath, contentType: "image/jpeg", fileName: filename);
		            }, cancellationToken: token);

		return req;
	}

	protected override async Task<IDocument> GetSourceAsync(SearchResult sr, SearchQuery query, CancellationToken token = default)
	{
		Task<IFlurlResponse> req = null;
		IFlurlResponse       res = null;

		//todo

		if (query.AllocImage.IsUrl) {
			req = SearchUrlAsync(query, token);
			res = await req.ConfigureAwait(false);
		}
		else if (query.AllocImage.IsFile) {
			req = SearchFileAsync(query, token);
			res = await req.ConfigureAwait(false);
		}
		else {
			return null;
		}

		var requestMessage = res.ResponseMessage.RequestMessage;
		m_logger.LogTrace("{Uri} {Code}", requestMessage?.RequestUri, res.StatusCode);

		// var stream = await res.GetStringAsync();
		/*var url = res.ResponseMessage.RequestMessage.RequestUri;

		using var res2 = await Client.Request(url)
			                 .WithTimeout(Timeout)
			                 .WithCookie(Nid.Name, Nid.Value)

			                 // .WithHeaders(Headers)
			                 .GetAsync(cancellationToken: token);

		var resData = await res2.GetStreamAsync();*/
		// var str = await res.GetStringAsync().ConfigureAwait(false);

		var resData = await res.GetStreamAsync().ConfigureAwait(false);

		var parser = new HtmlParser(new HtmlParserOptions
		{
			IsScripting                         = true,
			IsStrictMode                        = false,
			IsAcceptingCustomElementsEverywhere = true,
			IsEmbedded                          = true
		});

		var doc = await parser.ParseDocumentAsync(resData).ConfigureAwait(false);

		// BrowsingContext.New(Configuration.Default.WithCookies().WithCss());

		return doc;
	}

	private Task<IFlurlResponse> SearchUrlAsync(SearchQuery query, CancellationToken token)
	{
		return SearchUrlAsync(query.Upload.Url, token);
	}

	private Task<IFlurlResponse> SearchUrlAsync(Url url, CancellationToken token)
	{
		string               endpoint;
		Task<IFlurlResponse> req;
		endpoint = "uploadbyurl";

		var req1 = Client.Request(Url, endpoint)
		                 .SetQueryParam("hl", HlParam)
		                 .SetQueryParam("url", url)
		                 .WithCookies(Jar)

		                 // .WithCookie(Nid.Name, Nid.Value)
		                 .WithHeaders(Headers)
		                 .WithTimeout(Timeout);

		req = req1.GetAsync(cancellationToken: token);

		// var sz = await (await req).GetStringAsync();

		return req;
	}

	protected override Url GetRawUrl(SearchQuery query)
	{
		return base.GetRawUrl(query);
	}

	public override async ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		var ok = await base.ApplyConfigAsync(cfg, ct);

		var cs = await CookiesSource.GetOrLoadCookiesAsync(ct);

		foreach (ICookie cookie in cs) {
			if (cookie.OriginalName == "NID") {
				var fc = cookie.AsFlurlCookie(URL_BASE);
				if (fc.Domain.Contains("google")) {
					Jar.AddOrReplace(fc);

				}
			}
		}

		return ok;
	}

}

public record GoogleLensItem : SearchResultItem, IParseableResultItem<GoogleLensItem, INode>
{

	// public string SiteName { get; private set; }

	// public Url Link { get; private set; }

	public string Ping { get; private set; }


	private GoogleLensItem(SearchResult r) : base(r) { }

	public static GoogleLensItem Parse(INode n, SearchResult r)
	{
		var gli = new GoogleLensItem(r);

		if (n is IHtmlElement e) {
			var attrHref = e.Attributes["href"];
			var attrPing = e.Attributes["ping"];
			var title    = e.QuerySelector(".Yt787")?.TextContent;

			//e.QuerySelector("//*[class*='gdOPf q07dbf uhHOwf ez24Df']");
			// var siteName = e.SelectNodes("//*[contains(@class,'gdOPf')]");
			//R8BTeb q8U8x LJEGod du278d i0Rdmd
			var siteName = e.QuerySelector(".R8BTeb");
			gli.Url   = attrHref?.Value;
			gli.Title = title;
			gli.Ping  = attrPing?.Value;
			gli.Site  = siteName.TextContent;
		}

		return gli;
	}

}