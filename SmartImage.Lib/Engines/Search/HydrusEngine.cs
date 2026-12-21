using System;
using System.Collections.Generic;
using System.Text;
using Flurl.Http.Configuration;
using Kantan.Utilities;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Hydrus;
using SmartImage.Lib.Hydrus.Data;

namespace SmartImage.Lib.Engines.Search;

public class HydrusEngine : BaseSearchEngine
{

	private readonly HydrusClient m_client;

	public HydrusEngine(HydrusClient client) : base(client.EndpointUrl)
	{
		m_client = client;
	}

	public override SearchEngineOptions Option => SearchEngineOptions.Hydrus;

	public HydrusQuery GetHydrusQuery(SearchQuery q)
	{
		var shaStr = HashHelper.Sha256.ToString(q.AllocImage.CryptoHash);
		return shaStr;
	}

	public override async Task<SearchResult> GetResultAsync(SearchQuery query, CancellationToken ct = default)
	{
		return default;
	}

	protected override SearchResult GetRawResult(SearchQuery query)
	{
		return base.GetRawResult(query);
	}

	protected override Url GetRawUrl(SearchQuery query)
	{
		return base.GetRawUrl(query);
	}

	public override void ConfigureClient(IFlurlClientBuilder builder)
	{
		base.ConfigureClient(builder);
	}

	public override async ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		return await base.ApplyConfigAsync(cfg, ct);
	}

	public override void Dispose()
	{
		base.Dispose();
		m_client.Dispose();
	}

}

public record HydrusResult : SearchResultItem
{

	internal HydrusResult(SearchResult r, bool isRaw = false) : base(r, isRaw) { }

}