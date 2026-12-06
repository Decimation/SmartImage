using AngleSharp.Html.Dom;
using Flurl.Http;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Images.Alloc;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using AngleSharp.Html.Parser;

namespace SmartImage.Lib.Images;

[Flags]
public enum ImageUrlParseOptions
{

	None      = 0,
	Heuristic = 1 << 0,

}

public class ImageScannerBase
{

	// public IFlurlClient Client { get; protected set; }

	public ImageUrlParseOptions ParseMethod { get; set; }

	public ImageScannerBase() { }

	/// <summary>
	/// Parses image URLS using <see cref="IHtmlDocument.Links"/> and <see cref="IHtmlDocument.Images"/>
	/// </summary>
	public IEnumerable<string> ParseImageUrls(string html, Url url)
	{
		var heuristic = ParseMethod.HasFlag(ImageUrlParseOptions.Heuristic);
		var heuUrls   = ImageScanner.ParseImageUrls(html, url, heuristic);

		return heuUrls;
	}

	protected virtual async ValueTask<string> GetDocument(IAllocImage ai, CancellationToken ct = default)
	{
		await using var src    = ai.GetSource();
		using var       parser = new StreamReader(src);
		var             doc    = await parser.ReadToEndAsync(ct);
		return doc;

	}

	public virtual Task<bool> ScanAsync(IScannableItem item, ChannelWriter<ScannedResultItem> cw, CancellationToken ct = default)
		=> ScanAsync<ScannedResultItem>(item, cw, ct);

	public virtual async Task<bool> ScanAsync<TAllocSource>(IScannableItem item, ChannelWriter<TAllocSource> cw, CancellationToken ct = default)
		where TAllocSource : IFromSourceItem<TAllocSource, IResultItem>, IScannedParse<TAllocSource>
	{
		var ai = await AllocImageStream.FromSourceAsync(item.Url, autoInit: true, autoDisposeOnError: false, ct);
		
		await cw.WaitToWriteAsync(ct);

		bool ok = false;

		switch (ai) {
			case { HasImage: true }:
			{
				var tItem = TAllocSource.Parse(item, ai);
				ok = cw.TryWrite(tItem); //todo
				break;
			}

			case { HasSource: true }:
			{
				var doc  = await GetDocument(ai, ct);
				var urls = ParseImageUrls(doc, item.Url).ToArray();

				ok = urls.Length > 0;

				await Parallel.ForEachAsync(urls, ct, async (url, token) =>
				{
					var aiUrl = await AllocImageStream.FromSourceAsync(url, ct: token);

					if (aiUrl is { HasImage: true }) {
						var srAiUrl = TAllocSource.Parse(item, aiUrl);
						ok = cw.TryWrite(srAiUrl); //todo
					}
					else {
						aiUrl?.Dispose();
					}
				});
				break;
			}
		}

	ret:
		return cw.TryComplete() && ok;
	}

}