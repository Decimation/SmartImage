using System.Diagnostics;
using System.Net;
using AngleSharp.Io;
using Flurl.Http;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Engines.Search;
using SmartImage.Lib.Internal;
using SmartImage.Lib.NetData.Cookies;

namespace SmartImage.Lib.NetData.Utilities;

public sealed class CookiesSourceHttpHandler : DelegatingHandler
{

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(CookiesSourceHttpHandler));

	private readonly CookieContainer m_jar;

	private readonly Lock m_lock;

	private bool m_filled;

	[CBN]
	public CookiesSource Cookies { get; set; }

	public List<string> Domains { get; }

	public CookiesSourceHttpHandler() : this(new CookieContainer()) { }

	private CookiesSourceHttpHandler(CookieContainer jar) : base(new SocketsHttpHandler
	{
		CookieContainer        = jar,
		AutomaticDecompression = DecompressionMethods.All
	})
	{
		m_lock = new Lock();
		m_jar  = jar;

		Domains = [EHentaiEngine.EHentaiBase.Host, EHentaiEngine.ExHentaiBase.Host];
	}

	public bool AddReceiver(ICookiesReceiver receiver)
	{
		
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
	{
		FillJar();
		req.Headers.TryAddWithoutValidation(HeaderNames.UserAgent, R1.UserAgent1);

		var res = await base.SendAsync(req, ct).ConfigureAwait(false);
		s_logger.LogDebug("[{Uri}] | {Sc} | {Ct}", req.RequestUri, res.StatusCode, res.Content.Headers.ContentType);
		return res;
	}

	// Lazy, because cookies are loaded when the first search starts

	private void FillJar()
	{
		lock (m_lock) {
			if (m_filled || Cookies is not { Count: > 0 } src || !src.IsLoaded(CookiesSourceType.Firefox)) {
				return;
			}

			foreach (var cookie in src.Where(c => Domains.Any(d => HttpDataUtilities.IsInDomain(c.Domain, d)))) {
				try {
					m_jar.Add(cookie);
				}
				catch (CookieException e) {
					s_logger.LogError(e, "Fill jar : {Name}, {Msg}", cookie.Name, e.Message);
				}
			}

			m_filled = true;
		}
	}

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);
		s_logger.LogTrace("Disposing cookie source HTTP handler");
	}

}