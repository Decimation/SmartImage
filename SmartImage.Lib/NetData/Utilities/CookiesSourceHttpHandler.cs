using System.Diagnostics;
using System.Net;
using Flurl.Http;
using SmartImage.Lib.NetData.Cookies;

namespace SmartImage.Lib.NetData.Utilities;

public sealed class CookiesSourceHttpHandler : DelegatingHandler
{

	private const string USER_AGENT =
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";

	private readonly CookieContainer m_jar;
	private readonly Lock            m_lock = new();
	private          bool            m_filled;

	public CookiesSource? Cookies { get; set; }

	public CookiesSourceHttpHandler() : this(new CookieContainer()) { }
	private static readonly string[] s_domains = ["exhentai.org", "e-hentai.org"];
	private CookiesSourceHttpHandler(CookieContainer jar) : base(new SocketsHttpHandler
	{
		CookieContainer        = jar,
		AutomaticDecompression = DecompressionMethods.All
	})
	{
		m_jar = jar;
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
	{
		FillJar();
		req.Headers.TryAddWithoutValidation("User-Agent", USER_AGENT);

		var res = await base.SendAsync(req, ct).ConfigureAwait(false);
		Debug.WriteLine($"[thumb] {(int) res.StatusCode} {res.Content.Headers.ContentType} {req.RequestUri}");
		return res;
	}

	// Lazy, because cookies are loaded when the first search starts
	private void FillJar()
	{
		lock (m_lock) {
			if (m_filled || Cookies is not { } src || !src.IsLoaded(CookiesSourceType.Firefox)) {
				return;
			}

			foreach (var c in src.Where(c => s_domains.Any(d => IsInDomain(c.Domain, d)))) {
				try {
					m_jar.Add(c);
				}
				catch (CookieException e) {
					Debug.WriteLine($"[thumb] skipped cookie {c.Name}: {e.Message}");
				}
			}

			m_filled = true;
		}
	}

	private static bool IsInDomain(string host, string domain)
	{
		host = host.TrimStart('.');

		return host.Equals(domain, StringComparison.OrdinalIgnoreCase)
		       || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
	}

}