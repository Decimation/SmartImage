using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using Flurl.Http.Configuration;
using Kantan.Utilities;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Engines.Search.Base;
using SmartImage.Lib.Hydrus;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Images.Alloc;

namespace SmartImage.Lib.Engines.Search;

public class HydrusEngine : BaseSearchEngine, INotifyPropertyChanged
{

	private readonly HydrusClient m_client;


	public HydrusEngine(HydrusClient client) : base(client.EndpointUrl)
	{
		m_client = client;
	}

	public HydrusEngine() : this(new HydrusClient()) { }

	public override SearchEngineOptions Option => SearchEngineOptions.Hydrus;

	public override async Task<SearchResult> GetResultAsync(SearchQuery query, CancellationToken ct = default)
	{
		var sr = await base.GetResultAsync(query, ct);
		var hq = HydrusQuery.FromSearchQuery(query);

		if (query.AllocImage is AllocImageUrl { } url) {
			var hFiles = await m_client.GetUrlFilesAsync(url.Url, ct: ct);

			if (hFiles.UrlFileStatuses != null)
				foreach (var hFile in hFiles.UrlFileStatuses) { }
		}

		var hfMetadata = await m_client.GetFileMetadataAsync(hq, ct: ct);

		if (hfMetadata.Metadata is { }) {
			foreach (var hfm in hfMetadata.Metadata) {
				var sri = new HydrusResult(sr)
				{
					Url       = hfm.KnownUrls.FirstOrDefault(),
					Width     = hfm.Width,
					Height    = hfm.Height,
					ExtraData = hfm,
				};
				sr.Results.Add(sri);
			}

		}

		return sr;
	}

	protected override SearchResult GetRawResult(SearchQuery query)
	{
		var rawResult = base.GetRawResult(query);


		return rawResult;
	}

	protected override Url GetRawUrl(SearchQuery query)
	{
		return m_client.EndpointUrl;
	}

	public override void ConfigureClient(IFlurlClientBuilder builder)
	{
		base.ConfigureClient(builder);
	}

	public override async ValueTask<bool> ApplyConfigAsync(SearchConfig cfg, CancellationToken ct = default)
	{
		var ok = await base.ApplyConfigAsync(cfg, ct);

		// HydrusClient ??= new HydrusClient(cfg.HydrusApiUrl, cfg.HydrusKey);

		m_client.EndpointUrl = cfg.HydrusApiUrl;
		m_client.Key         = cfg.HydrusKey;

		return ok && !String.IsNullOrWhiteSpace(cfg.HydrusApiUrl) && !String.IsNullOrWhiteSpace(cfg.HydrusKey);
	}

	public override void Dispose()
	{
		base.Dispose();
		m_client.Dispose();
	}

	public event PropertyChangedEventHandler PropertyChanged;

	protected virtual void OnPropertyChanged([CMN] string propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected bool SetField<T>(ref T field, T value, [CMN] string propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
			return false;

		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}

}

public record HydrusResult : SearchResultItem
{

	internal HydrusResult(SearchResult r, bool isRaw = false) : base(r, isRaw) { }

}