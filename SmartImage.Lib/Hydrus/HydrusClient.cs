using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Flurl.Http;
using Flurl.Http.Configuration;
using SmartImage.Lib.Clients;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.NetData.Model;
using SmartImage.Lib.NetData.Utilities;
using EngineUtilities = SmartImage.Lib.Engines.EngineUtilities;

namespace SmartImage.Lib.Hydrus;

[RequiresUnreferencedCode("Client with serialization")]
public partial class HydrusClient : INotifyPropertyChanged, IDisposable, IEndpointUrl, IClient
{

	public IFlurlClient Client => HttpDataUtilities.ClientBase.GetOrAdd(nameof(HydrusClient), Endpoint, ConfigureClient);

	public void ConfigureClient(IFlurlClientBuilder builder)
	{
		EngineUtilities.CommonConfigure(builder, this);
		builder.Settings.UrlEncodedSerializer = new QueryStringSerializer(HydrusOptions);
		builder.Settings.JsonSerializer       = new DefaultJsonSerializer(HydrusOptions);

		// { HeaderNames.Accept, CONTENT_TYPE_CBOR },
		// { HeaderNames.ContentType, CONTENT_TYPE_CBOR },
	}

	public string Key
	{
		get
		{
			if (Client is { Headers: { } hdrs } && hdrs.TryGetFirst(HDR_HYDRUS_KEY, out var key)) {
				return key;
			}

			return null;
		}
		set
		{
			if (Client is { Headers: { } hdrs }) {
				hdrs.AddOrReplace(HDR_HYDRUS_KEY, value);
			}
		}
	}

	public Url Endpoint
	{
		get;
		set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(Client));
				OnPropertyChanged(nameof(IsValid));
				Client.BaseUrl = value;
			}
		}
	}

	[MNNW(true, nameof(Endpoint), nameof(Key))]
	public bool IsValid => Endpoint != null && Key != null;

	public HydrusClient(string endpoint, string key) : this()
	{
		Endpoint = endpoint;
		Key      = key;
	}

	public HydrusClient() { }

	public async Task<HydrusFileHashResponse> GetFileHashesAsync(string hash, HashType srcHashType = HashType.Sha256, HashType desiredHashType = HashType.Sha256,
	                                                             CancellationToken ct = default)
	{

		using var res = await Client.Request(Url_GetFiles, "file_hashes")
		                            .SetQueryParams(new
		                            {
			                            hash,
			                            source_hash_type  = desiredHashType.ToString().ToLowerInvariant(),
			                            desired_hash_type = desiredHashType.ToString().ToLowerInvariant(),

			                            // cbor              = 1,
		                            })
		                            .GetAsync(cancellationToken: ct);

		var responseObj = await res.GetJsonAsync<HydrusFileHashResponse>();
		return responseObj;


	}

	public async Task<HydrusClientInfo> GetClientInfoAsync(CancellationToken ct = default)
	{
		using var res = await Client.Request("client_info")
		                            .GetAsync(cancellationToken: ct);

		return await res.GetJsonAsync<HydrusClientInfo>();
	}

	public async Task<HydrusFileMetadataResponse> GetFileMetadataAsync(HydrusQuery q, CancellationToken ct = default)
	{
		using var res = await Client.Request(Url_GetFiles, "file_metadata")
		                            .AddKeyValueQueryParams(q)
		                            .GetAsync(cancellationToken: ct);

		var respObj = await res.GetJsonAsync<HydrusFileMetadataResponse>();
		return respObj;
	}

	public async Task<Dictionary<string, HydrusFileRelationship>> GetFileRelationshipsAsync(HydrusQuery q, CancellationToken ct = default)
	{
		using var res = await Client.Request(Url_ManageFileRelationships, "get_file_relationships")
		                            .AddKeyValueQueryParams(q)
		                            .GetAsync(cancellationToken: ct);

		await using var stream = await res.GetStreamAsync();
		var             node   = await JsonNode.ParseAsync(stream, cancellationToken: ct);

		if (node != null) {
			var fileRelNode = node["file_relationships"];

			var re = fileRelNode.Deserialize<Dictionary<string, HydrusFileRelationship>>(HydrusOptions);
			return re;
		}

		return null;
	}

	[MDR]
	public async Task<IFlurlResponse> GetFileAsync(HydrusQuery q, CancellationToken ct = default)
	{
		var res = await Client.Request(Url_GetFiles, "file")
		                      .AddKeyValueQueryParams(q)
		                      .GetAsync(cancellationToken: ct);

		return res;
	}

	[MDR]
	public async Task<IFlurlResponse> GetFileThumbnailAsync(HydrusQuery q, CancellationToken ct = default)
	{
		var res = await Client.Request(Url_GetFiles, "thumbnail")
		                      .AddKeyValueQueryParams(q)
		                      .GetAsync(cancellationToken: ct);

		return res;
	}


	/// <summary>
	/// <a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#add_urls_get_url_info">See</a>
	/// </summary>
	public async Task<HydrusDetailedKnownUrl> GetUrlInfoAsync(string url, CancellationToken ct = default)
	{
		using var res = await Client.Request(Url_AddUrls, "get_url_info")
		                            .SetQueryParams(new { url })
		                            .GetAsync(cancellationToken: ct);

		return await res.GetJsonAsync<HydrusDetailedKnownUrl>();
	}

	/// <summary>
	/// <a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#add_urls_get_url_files">See</a>
	/// </summary>
	public async Task<HydrusUrlFilesResponse> GetUrlFilesAsync(string url, bool doubleCheckFs = false, CancellationToken ct = default)
	{
		using var res = await Client.Request(Url_AddUrls, "get_url_files")
		                            .SetQueryParams(new
		                            {
			                            url,
			                            doublecheck_file_system = doubleCheckFs.ToString().ToLowerInvariant()
		                            })
		                            .GetAsync(cancellationToken: ct);

		return await res.GetJsonAsync<HydrusUrlFilesResponse>();
	}

	/// <summary>
	/// <a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#get_files_search_files">See</a>
	/// </summary>
	public async Task<HydrusSearchFilesResponse> SearchFilesAsync(HydrusSearchFilesQuery query, CancellationToken ct = default)
	{
		using var res = await Client.Request(Url_GetFiles, "search_files")
		                            .SetQueryParams(query.ToKeyValues())
		                            .GetAsync(cancellationToken: ct);

		return await res.GetJsonAsync<HydrusSearchFilesResponse>();

	}

	public async Task<List<FlurlCookie>> GetCookiesAsync(string domain, CancellationToken ct = default)
	{
		using var res = await Client.Request(Url_ManageCookies, "get_cookies")
		                            .SetQueryParams(new { domain })
		                            .GetAsync(cancellationToken: ct);

		using var streamAsync = await res.GetStreamAsync();
		var       node        = await JsonNode.ParseAsync(streamAsync, cancellationToken: ct);
		var       cookies     = node["cookies"].AsArray();
		var       cookieCol   = new List<FlurlCookie>(cookies.Count);

		foreach (var cookie in cookies) {
			var ckItems = cookie.AsArray();

			//[ name, value, domain, path, expires ] 

			var cookieObj = new FlurlCookie(ckItems[0].ToString(), ckItems[1].ToString())
			{
				Domain = ckItems[2].ToString(),
				Path   = ckItems[3].ToString(),
			};

			if (ckItems.Count >= 4 && ckItems[4] is { } expiry) {
				cookieObj.Expires = DateTimeOffset.FromUnixTimeMilliseconds(expiry.GetValue<long>());
			}

			cookieCol.Add(cookieObj);
		}

		return cookieCol;
	}

	public void Dispose()
	{
		GC.SuppressFinalize(this);
		Client.Dispose();
	}

#region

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

#endregion

}