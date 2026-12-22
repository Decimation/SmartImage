using System.Text.RegularExpressions;
using System.Threading.Channels;
using AngleSharp.Html.Dom;
using Flurl.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
using SmartImage.Lib.NetData.Utilities;
using SmartImage.Lib.Results;

// ReSharper disable InconsistentNaming

namespace SmartImage.Lib.Images.Scan;

public partial class ImageScanner
{

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(ImageScanner));

	public static IFlurlClient Client { get; internal set; }

	static ImageScanner()
	{
		Client = (FlurlClient) FlurlHttp.Clients.GetOrAdd(nameof(ImageScanner), null, static builder =>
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

#region Image formats

	public static readonly IImageFormat[] ImageFormats = [PngFormat.Instance, JpegFormat.Instance, BmpFormat.Instance, GifFormat.Instance, WebpFormat.Instance];

	public static readonly string[] FormatExtensions = [.. ImageFormats.SelectMany(static fmt => fmt.FileExtensions)];

	public static readonly string[] ImageUrlSegmentBlacklist = ["thumbs", ".svg", ".ico", "twitter.svg", "pinterest.svg", "favicon", "logo"];

#endregion

#region Regex

	[GeneratedRegex("""(?i)<(?:img|video|source)\s[^>]*src(?:set)?=[\"]?(?<URL>[^\"\s>]+)""", RegexOptions.Compiled, "en-US")]
	private static partial Regex r_imgSrc();

	[GeneratedRegex("""(?i)(?:[^?&#"'>\s]+)\.(?:jpe?g|jpe|png|gif|web[mp]|mp4|mkv|og[gmv]|opus)(?:[^"'<>\s]*)?""", RegexOptions.Compiled, "en-US")]
	private static partial Regex r_imgExt();

	[GeneratedRegex("""(?i)(?:<base\s.*?href=[\"]?)(?<url>[^\"' >]+)""", RegexOptions.Compiled, "en-US")]
	private static partial Regex r_imgHtml();

#endregion

	public SizeExtrema? SizeFilter { get; set; }

	public ImageScannerOptions Options { get; set; }


	protected virtual async ValueTask<string> GetDocument(IAllocSource ai, CancellationToken ct = default)
	{
		await using var src    = ai.GetSource();
		using var       parser = new StreamReader(src);
		var             doc    = await parser.ReadToEndAsync(ct);
		return doc;
	}

	public virtual Task<bool> ScanAsync(IScannableItem item, ChannelWriter<ScannedResultItem> cw, CancellationToken ct = default)
		=> ScanAsync<ScannedResultItem>(item, cw, ct);

	public virtual async Task<bool> ScanAsync<TAllocSource>(IScannableItem item, ChannelWriter<TAllocSource> cw, CancellationToken ct = default)
		where TAllocSource : IParseableResultImage<TAllocSource>
	{
		// todo: static abstract T for AllocImageStream
		var ai = await AllocImageStream.FromSourceAsync(item.Url, autoInit: true, autoDisposeOnError: false, ct);

		await cw.WaitToWriteAsync(ct);

		bool ok = false;

		switch (ai) {
			case { HasImage: true }:
			{
				var filtOk = SizeFilter?.Check(ai) ?? true;

				if (filtOk) {
					var tItem = TAllocSource.Parse(item, ai);
					ok = cw.TryWrite(tItem); //todo
				}

				break;
			}

			case { HasSource: true }:
			{
				var doc  = await GetDocument(ai, ct);
				var urls = ParseImageUrls(doc, item.Url).ToArray();

				ok = urls.Length > 0;

				await Parallel.ForEachAsync(urls, ct, async (url, token) =>
				{
					var curAi = await AllocImageStream.FromSourceAsync(url, ct: token);

					if (curAi is { HasImage: true }) {

						var filtOk = SizeFilter?.Check(curAi) ?? true;

						if (filtOk) {
							var srAiUrl = TAllocSource.Parse(item, curAi);

							// item.ScannedItems.Add(srAiUrl);
							ok = cw.TryWrite(srAiUrl); //todo
						}
					}
					else {
						curAi?.Dispose();
					}
				});
				break;
			}
		}

		return cw.TryComplete() && ok;
	}

	/// <summary>
	/// Parses image URLs using adapted <em><c>gallery-dl</c></em> regex 
	/// </summary>
	public static IEnumerable<string> ParseImageUrls(string html, Url url, ImageScannerOptions opt = ImageScannerOptions.Heuristic)
	{
		var imgUrlsSrc = r_imgSrc().Matches(html).Select(static m => m.Groups["URL"].Value);
		var imgUrlsExt = r_imgExt().Matches(html).Select(static m => m.Value);
		var imgUrls    = imgUrlsSrc.Concat(imgUrlsExt);

		if (opt.HasFlag(ImageScannerOptions.Heuristic)) {
			imgUrls = imgUrls.Where(static u => !ImageUrlSegmentBlacklist.Any(u.Contains));
		}

		Match baseMatch = r_imgHtml().Match(html);

		string baseUrl;

		if (baseMatch.Success) {
			baseUrl = baseMatch.Groups["url"].Value.TrimEnd(HttpDataUtilities.URL_DELIM);
		}
		else {
			if (url.ToString().EndsWith(HttpDataUtilities.URL_DELIM)) {
				baseUrl = url.ToString().TrimEnd(HttpDataUtilities.URL_DELIM);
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
			if (u.StartsWith(HttpDataUtilities.HttpSchemes[0]))
				return u;

			if (u.StartsWith("//"))
				return Url.Combine(url.Scheme, u.TrimStart(HttpDataUtilities.URL_DELIM));

			if (u.StartsWith(HttpDataUtilities.URL_DELIM))
				return Url.Combine(url.Root, u);

			// return baseUrl + URL_DELIM + u;
			return Url.Combine(baseUrl, HttpDataUtilities.URL_DELIM.ToString(), u);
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

}

[Flags]
public enum ImageScannerOptions
{

	None      = 0,
	Heuristic = 1 << 0,

}