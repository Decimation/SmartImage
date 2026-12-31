// Author: Deci | Project: SmartImage.Lib | Name: WebSearchEngine.cs
// Date: 2024/06/06 @ 14:06:00

using System.Diagnostics;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.Lib.Results;

namespace SmartImage.Lib.Engines.Search.Base;

/// <summary>
/// Represents a search engine whose results are parsed: <para />
/// <typeparamref name="TSource"/> &#8594; <typeparamref name="TData"/> &#8594; <typeparamref name="TItem"/>
/// </summary>
public abstract class ParsedSearchEngine<TItem, TData, TSource> : BaseSearchEngine
	where TItem : IResultItem
{

	protected ParsedSearchEngine([MN] Url url, CookiesSource src = null) : base(url, src) { }


	public override async Task<SearchResult> GetResultAsync(SearchQuery query, CancellationToken ct = default)
	{
		var res = await base.GetResultAsync(query, ct);

		TSource src = default;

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

	protected abstract ValueTask<TData> ParseSourceToData(TSource src);

	protected abstract ValueTask<IEnumerable<TItem>> ParseDataToItems(TData source, SearchResult r);

	[ICBN]
	[MURV]
	protected abstract Task<TSource> GetSourceAsync(SearchResult sr, SearchQuery query, CancellationToken token = default);

	protected abstract bool ValidateSource([NNW(true)] TSource src);

}