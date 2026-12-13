// Read S SmartImage.Lib BaseImageHost.cs
// 2023-07-08 @ 8:13 PM

using System.Text.RegularExpressions;
using AngleSharp.Html.Dom;
using AngleSharp.Io;
using Flurl.Http;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SmartImage.Lib.Utilities;

// ReSharper disable PrivateFieldCanBeConvertedToLocalVariable

// ReSharper disable UnusedMember.Global
// ReSharper disable SuggestVarOrType_Elsewhere
// ReSharper disable InconsistentNaming

#pragma warning disable CA1041

namespace SmartImage.Lib.Images;

public static partial class ImageUtilities
{

	public static FlurlClient Client { get; }

	private static readonly ILogger s_logger;

	static ImageUtilities()
	{
		s_logger = AppSupport.Factory.CreateLogger(nameof(ImageUtilities));

		Client = (FlurlClient) FlurlHttp.Clients.GetOrAdd(nameof(ImageUtilities), null, static builder =>
		{
			builder.Settings.Redirects.ForwardAuthorizationHeader = true;

			// builder.Settings.Redirects.AllowSecureToInsecure      = true;
			builder.Settings.AllowedHttpStatusRange = "*";
			builder.Settings.HttpVersion            = "2.0";

			builder.Headers.AddOrReplace(HeaderNames.UserAgent, R1.UserAgent1);

			builder.BeforeCall(call =>
			{
				// TODO: handle call basis
				var host = call.Request.Url.Host;

				if (host == "danbooru.donmai.us" || host.Contains("zerochan")) {
					// For whatever reason danbooru doesn't like "real" user agents, so we use our program name
					call.Request.WithHeader(HeaderNames.UserAgent, R1.Name);
				}

			});

			// builder.AllowAnyHttpStatus();

			builder.WithAutoRedirect(true);

			builder.OnError(static f =>
			{
				s_logger.LogError(f.Exception, "{Call}", f);
				f.ExceptionHandled = true;

				// Debugger.Break();
			});
		});

	}

#region Regex

	[GeneratedRegex("""(?i)<(?:img|video|source)\s[^>]*src(?:set)?=[\"]?(?<URL>[^\"\s>]+)""", RegexOptions.Compiled, "en-US")]
	private static partial Regex r_imgSrc();

	[GeneratedRegex("""(?i)(?:[^?&#"'>\s]+)\.(?:jpe?g|jpe|png|gif|web[mp]|mp4|mkv|og[gmv]|opus)(?:[^"'<>\s]*)?""", RegexOptions.Compiled, "en-US")]
	private static partial Regex r_imgExt();

	[GeneratedRegex("""(?i)(?:<base\s.*?href=[\"]?)(?<url>[^\"' >]+)""", RegexOptions.Compiled, "en-US")]
	private static partial Regex r_imgHtml();

#endregion

#region Images

	public static readonly IImageFormat[] ImageFormats = [PngFormat.Instance, JpegFormat.Instance, BmpFormat.Instance, GifFormat.Instance, WebpFormat.Instance];

	public static readonly string[] FormatExtensions = [.. ImageFormats.SelectMany(static fmt => fmt.FileExtensions)];

#endregion

#region Scanning/parsing

	public static readonly string[] UrlSegmentBlacklist = ["thumbs", ".svg", ".ico", "twitter.svg", "pinterest.svg", "favicon", "logo"];

	public static readonly string[] HttpSchemes = ["http", "https"];

	internal const char URL_DELIM = '/';


	/// <summary>
	/// Parses image URLs using adapted <em><c>gallery-dl</c></em> regex 
	/// </summary>
	public static IEnumerable<string> ParseImageUrls(string html, Url url, bool heuristicFilter = true)
	{
		var imgUrlsSrc = r_imgSrc().Matches(html).Select(static m => m.Groups["URL"].Value);
		var imgUrlsExt = r_imgExt().Matches(html).Select(static m => m.Value);
		var imgUrls    = imgUrlsSrc.Concat(imgUrlsExt);

		if (heuristicFilter) {
			imgUrls = imgUrls.Where(static u => !UrlSegmentBlacklist.Any(u.Contains));
		}

		Match  baseMatch = r_imgHtml().Match(html);

		string baseUrl;
		if (baseMatch.Success) {
			baseUrl = baseMatch.Groups["url"].Value.TrimEnd(URL_DELIM);
		}
		else {
			if (url.ToString().EndsWith(URL_DELIM)) {
				baseUrl = url.ToString().TrimEnd(URL_DELIM);
			}
			else {
				baseUrl = Url.Parse(url); //todo

				// or Path.GetDirectoryName?
			}
		}

		imgUrls = imgUrls.Distinct().Where(static e =>
		{
			if (e.StartsWith("url(")) {
				return false;
			}

			return Url.IsValid(e);
		});

		var abs = imgUrls.Select(u =>
		{
			if (u.StartsWith(HttpSchemes[0]))
				return u;

			if (u.StartsWith("//"))
				return Url.Combine(url.Scheme, u.TrimStart(URL_DELIM));

			if (u.StartsWith(URL_DELIM))
				return Url.Combine(url.Root, u);

			// return baseUrl + URL_DELIM + u;
			return Url.Combine(baseUrl, URL_DELIM.ToString(), u);
		});

		return abs;
	}

	/// <summary>
	/// Parses image URLS using <see cref="IHtmlDocument.Links"/> and <see cref="IHtmlDocument.Images"/>
	/// </summary>
	public static IEnumerable<string> ParseImageUrls(IHtmlDocument doc)
	{
		var links  = doc.Links.Select(static x => x.GetAttribute(Serialization.Atr_href));
		var images = doc.Images.Select(static x => x.Source);
		var union  = links.Union(images).Distinct();

		return union;
	}

	public static async ValueTask<IFlurlResponse> GetResponseAsync(Url value, CancellationToken ct)
	{
		var response = await Client.Request(value)
		                           .OnError(act => { act.ExceptionHandled = true; })
		                           .GetAsync(cancellationToken: ct);

		return response;
	}

#endregion

}