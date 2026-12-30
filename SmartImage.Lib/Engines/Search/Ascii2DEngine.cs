// Author: Deci | Project: SmartImage.Lib | Name: Ascii2DEngine.cs
// Date: 2024/06/06 @ 14:06:00

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using AngleSharp.XPath;
using FlareSolverrSharp.Exceptions;
using FlareSolverrSharp.Types;
using Flurl.Http;
using Kantan.Net.Utilities;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Clients;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.Results;

// ReSharper disable CognitiveComplexity
// ReSharper disable IdentifierTypo
// ReSharper disable StringLiteralTypo

namespace SmartImage.Lib.Engines.Search;

public sealed class Ascii2DEngine : WebSearchEngine<Ascii2DItem, IList<INode>>, ICookiesReceiver, ISearchConfigReceiver
{

	private static readonly TimeSpan s_defaultTimeout = TimeSpan.FromSeconds(30);

	public override SearchEngineOptions Option => SearchEngineOptions.Ascii2D;

	public CookieJar Jar { get; }

	public const string ALT_URL = "https://ascii2d.obfs.dev/search/url/";

	public const string MAIN_URL = "https://ascii2d.net/search/url/";

	private FlareSolverrClient m_fsClient;

	public CookiesSource CookiesSource { get; set; }

	public Ascii2DEngine(CookiesSource cookiesSrc = null) : base(MAIN_URL)
	{
		Timeout       = s_defaultTimeout;
		MaxLength     = 10_000_000;
		Jar           = new CookieJar();
		CookiesSource = cookiesSrc ?? new();

	}

	// public const int MAX_WIDTH = 1000;

	protected override Url GetRawUrl(SearchQuery query)
	{
		var url = base.GetRawUrl(query);

		/*url = url.SetQueryParams(new
		{
			type = "color"
		});*/

		/*
		 * URL parameters
		 *
		 * color	https://ascii2d.net/search/color/<hash>
		 * detail	https://ascii2d.net/search/bovw/<hash>
		 *
		 */

		return url;
	}


	protected override ValueTask<IList<INode>> ParseSourceToData(IDocument src)
	{
		var nodes = src.Body.SelectNodes(Serialization.S_Ascii2D_Images2);

		var cnt = nodes.RemoveAll(static x =>
		{
			var e = x as IHtmlElement;

			var b = e.Children is { Length: 1 } && e.Children[0].ClassName.Contains("hidden-md");

			return b;
		});

		return ValueTask.FromResult<IList<INode>>(nodes);
	}

	protected override ValueTask<IEnumerable<Ascii2DItem>> ParseDataToItems(IList<INode> source, SearchResult r)
	{
		return ValueTask.FromResult(source.Select(node => Ascii2DItem.Parse(node, r)));
	}

	protected override async Task<IDocument> GetSourceAsync(SearchResult sr, SearchQuery query, CancellationToken token = default)
	{
		var parser = new HtmlParser();

		try {

			var origin = sr.RawUrl;

			string str = null;

			if (m_fsClient is { IsInitialized: true }) {

				using var msg = new HttpRequestMessage(HttpMethod.Get, origin);

				var fsr     = await m_fsClient.Clearance.Solverr.SolveAsync(msg).ConfigureAwait(false);
				var cookies = fsr.Solution.Cookies;
				var newUrl  = fsr.Solution.Url;

				m_logger.LogTrace("{Name} using {Fs}: {CookieCnt} {NewUrl}", Name, fsr, cookies.Length, newUrl);

				foreach (FlareSolverrCookie cookie in cookies) {
					Jar.AddOrReplace(new FlurlCookie(cookie.Name, cookie.Value, fsr.Solution.Url));
				}

				str = fsr.Solution.Response;
			}
			else {
				using var res = await GetResponseByUrlAsync(origin, token).ConfigureAwait(false);

				/*if (res.StatusCode == (int) HttpStatusCode.BadGateway) {
					return null;
				}*/

				str = await res.GetStringAsync().ConfigureAwait(false);
			}

			var document = await parser.ParseDocumentAsync(str, token).ConfigureAwait(false);

			return document;
		}
		catch (FlareSolverrException fse) {
			m_logger.LogError(fse, "FlareSolverr exception");
		}
		catch (ArgumentException argE) {
			m_logger.LogError(argE, "Argument exception");
		}
		catch (TaskCanceledException tc) {
			m_logger.LogError(tc, "Task cancelled exception");
		}
		catch (FlurlHttpException e) {
			m_logger.LogError(e, "{Name} error in {Fn}", Name, nameof(GetSourceAsync));
		}

		return null;
	}

	private async Task<IFlurlResponse> GetResponseByUrlAsync(Url origin, CancellationToken token)
	{
		var res = await Client.Request(origin)
		                      .AllowAnyHttpStatus()
		                      .WithCookies(Jar)
		                      .WithTimeout(Timeout)
		                      .GetAsync(cancellationToken: token)
		                      .ConfigureAwait(false);
		return res;
	}

	public override async ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		var ok = await base.ApplyConfigAsync(cfg, ct);

		if (cfg.FlareSolverr) {
			m_fsClient = new FlareSolverrClient(cfg.FlareSolverrApiUrl);
			var fsOk = m_fsClient.IsInitialized;

			if (fsOk) {
				Timeout = s_defaultTimeout + TimeSpan.FromMilliseconds(m_fsClient.Clearance.MaxTimeout);
			}

			ok |= fsOk;
		}

		return ok;
	}

	public async ValueTask<bool> AddCookies()
	{
		if (CookiesSource is { Count: > 0 }) { }

		return true;
	}

	public override void Dispose()
	{
		base.Dispose();
		m_fsClient?.Dispose();
	}

}

public record Ascii2DItem : SearchResultItem, IParseableResultItem<Ascii2DItem, INode>
{

	public string HashString { get; private set; }

	public string Format { get; private set; }

	private Ascii2DItem(SearchResult r) : base(r) { }

	public static Ascii2DItem Parse(INode nx, SearchResult r)
	{
		var sri = new Ascii2DItem(r);

		var nxe = nx as IHtmlElement;

		var n      = nxe.Children[1];
		var imgBox = nxe.Children[0];
		var thumb  = imgBox.Children[0].Attributes["src"];

		sri.Thumbnail = Url.Combine(r.Engine.Url.Root, thumb?.Value);

		var info = n.ChildNodes.Where(static n1 => !String.IsNullOrWhiteSpace(n1.TextContent))
		            .ToArray();

		sri.HashString = info.First().TextContent;

		// ir.OtherMetadata.Add("Hash", hash);

		string[] data = info[1].TextContent.Split(' ');

		string[] res = data[0].Split('x');
		sri.Width  = Int32.Parse(res[0]);
		sri.Height = Int32.Parse(res[1]);

		sri.Format = data[1];

		string size   = data[2];
		string title1 = (n as IHtmlElement)?.FirstChild.TryGetAttribute("Title");

		if (info.Length >= 3) {
			var node2 = info[2];
			var desc  = info.Last().FirstChild;
			var ns    = desc.NextSibling;

			if (node2.ChildNodes is [_, { ChildNodes.Length: >= 2 }, ..]) {
				var node2Sub = node2.ChildNodes[1];

				if (node2Sub.ChildNodes.Length >= 8) {
					sri.Description = node2Sub.ChildNodes[3].TextContent.Trim();
					sri.Artist      = node2Sub.ChildNodes[5].TextContent.Trim();
					sri.Site        = node2Sub.ChildNodes[7].TextContent.Trim();
				}
			}

			if (ns.ChildNodes.Length >= 4) {
				var childNode = ns.ChildNodes[3];

				string l1 = ((IHtmlElement) childNode).GetAttribute(Serialization.Atr_href);

				if (l1 is not null) {
					sri.Url  =   new Url(l1);
					sri.Site ??= sri.Url.Host;
				}
			}
		}

		return sri;
	}

}