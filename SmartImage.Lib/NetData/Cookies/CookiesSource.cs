using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using Flurl.Http;
using JetBrains.Annotations;
using Kantan.Net.Web;
using Microsoft.Extensions.Logging;
using SmartImage.Lib.Internal;
using SmartImage.Lib.Internal.Integration;

namespace SmartImage.Lib.NetData.Cookies;

// public union UniCookie(Cookie, FlurlCookie, FirefoxCookie);

/// <summary>
/// Shared store of cookies, intended to be registered as a singleton (see <see cref="ServiceCollectionExtensions.AddSmartImage"/>).
/// Each source is read at most once; subsequent loads use the cached cookies.
/// </summary>
public sealed class CookiesSource : HashSet<Cookie>
{

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(CookiesSource));

	private readonly SemaphoreSlim m_loadLock = new(1, 1);

	// Written after m_cookies, so that a source marked as loaded is always visible in the snapshot

	public CookiesSourceType Loaded { get; private set; } = CookiesSourceType.None;


	/// <summary>
	/// Loads cookies from the specified source(s), unless they are already cached.
	/// </summary>
	/// <remarks>Failed loads and unavailable sources are not cached, so they are retried on the next call</remarks>
	public async ValueTask LoadAsync(CookiesSourceType type, CancellationToken ct = default)
	{
		if (IsLoaded(type)) {
			return;
		}

		await m_loadLock.WaitAsync(ct).ConfigureAwait(false);

		try {
			if (type.HasFlag(CookiesSourceType.Firefox) && !IsLoaded(CookiesSourceType.Firefox)) {
				var cookies = await ReadFirefoxCookiesAsync(ct).ConfigureAwait(false);

				if (cookies != null) {
					foreach (var cookie in cookies) {
						Add(cookie);
					}

					Loaded |= CookiesSourceType.Firefox;

					s_logger.LogDebug("Cached {Count} Firefox cookies", cookies.Count);
				}
			}
		}
		finally {
			m_loadLock.Release();
		}
	}

	public bool IsLoaded(CookiesSourceType type) => Loaded.HasFlag(type);

	/// <returns>Cookies, or <c>null</c> if Firefox or its cookies database is unavailable</returns>
	private static async Task<IList<Cookie>> ReadFirefoxCookiesAsync(CancellationToken ct)
	{
		var cookieFile = BaseOSIntegration.Integration.IsFirefoxInstalled
			                 ? FirefoxCookiesDatabaseReader.FindCookieFile()
			                 : null;

		if (cookieFile is not { Exists: true }) {
			s_logger.LogWarning("Could not find Firefox cookies file");
			return [];
		}

		using var rdr = new FirefoxCookiesDatabaseReader(cookieFile.FullName);
		await rdr.Connection.OpenAsync(ct).ConfigureAwait(false);

		var cookies = await rdr.ReadCookiesAsync().ConfigureAwait(false);

		return [.. cookies.Select(static x => x.AsCookie())];
	}

	public int AddRange(ISet<Cookie> src)
	{
		int f = src.Count(cookie => !Add(cookie));
		return f;
	}

}

[Flags]
public enum CookiesSourceType
{

	None    = 0,
	Firefox = 1,
	Hydrus  = 2,

}