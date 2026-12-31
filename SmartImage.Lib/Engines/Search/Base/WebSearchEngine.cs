// Author: Deci | Project: SmartImage.Lib | Name: WebSearchEngine.cs
// Date: 2025/08/07 @ 03:08:02

using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Flurl.Http;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.Results;

namespace SmartImage.Lib.Engines.Search.Base;

public abstract class WebSearchEngine<TItem, TData> : ParsedSearchEngine<TItem, TData, IDocument>
	where TItem : SearchResultItem
{

	protected CookieJar SourceJar { get;set; }

	protected WebSearchEngine(Url url, CookiesSource src = null) : base(url, src) { }

	protected override async Task<IDocument> GetSourceAsync(SearchResult sr, SearchQuery query, CancellationToken token = default)
	{
		var parser = new HtmlParser();

		using var res = await Client.Request(sr.RawUrl)
		                            .WithCookies(out var cj)
		                            .GetAsync(cancellationToken: token);
		
		var str = await res.GetStreamAsync();

		var document = await parser.ParseDocumentAsync(str, token);

		return document;
	}

	/// <inheritdoc />
	protected override bool ValidateSource(IDocument doc)
	{
		var notNull  = doc is { Body: not null };
		var notEmpty = doc is { TextContent: { } tc } && !String.IsNullOrWhiteSpace(tc);
		return notNull && notEmpty;
	}

}