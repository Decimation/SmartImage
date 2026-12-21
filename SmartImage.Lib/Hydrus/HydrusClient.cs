using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Dahomey.Cbor;
using Dahomey.Cbor.Serialization.Conventions;
using Flurl.Http;
using Flurl.Util;
using Microsoft.Net.Http.Headers;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Utilities;

namespace SmartImage.Lib.Hydrus;

public class HydrusClient : INotifyPropertyChanged, IDisposable
{

	private const string HDR_HYDRUS_KEY    = "Hydrus-Client-API-Access-Key";
	public const  string CONTENT_TYPE_CBOR = "application/cbor";

	public static readonly JsonSerializerOptions HydrusOptions = new()
	{
		PropertyNamingPolicy   = JsonNamingPolicy.SnakeCaseLower,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
		
	};

	public FlurlClient Client { get; }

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

	public string EndpointUrl
	{
		get => Client.BaseUrl;
		set => Client.BaseUrl = value;
	}

	[MNNW(true, nameof(EndpointUrl), nameof(Key))]
	public bool IsValid => EndpointUrl != null && Key != null;

	public HydrusClient(string endpoint, string key) : this()
	{
		EndpointUrl = endpoint;
		Key         = key;
	}

	public HydrusClient()
	{
		Client = new FlurlClient()
		{
			Settings =
			{
				UrlEncodedSerializer = new QueryStringSerializer(HydrusOptions)
			},
			Headers =
			{
				// { HeaderNames.Accept, CONTENT_TYPE_CBOR },
				// { HeaderNames.ContentType, CONTENT_TYPE_CBOR },
			}
		};
	}

	public async Task<HydrusFileHashResponse> GetFileHashesAsync(string hash, string hashType = "sha256")
	{
		using var res = await Client.Request("/get_files/file_hashes")
		                            .SetQueryParams(new
		                            {
			                            hash,
			                            source_hash_type  = hashType,
			                            desired_hash_type = hashType,

			                            // cbor              = 1,
		                            })
		                            .GetAsync();

		// var sz = await res.GetStringAsync();
		var stream = await res.GetStreamAsync();

		// var j      = await JsonNode.ParseAsync(stream);
		var j = JsonSerializer.Deserialize<HydrusFileHashResponse>(stream, HydrusOptions);
		return j;


	}

	public async Task<HydrusFileMetadataResponse> GetFileMetadataAsync(HydrusQuery q)
	{
		using var res = await Client.Request("/get_files/file_metadata")
		                            .AddKeyValueQueryParams(q)
		                            .GetAsync();

		var stream = await res.GetStreamAsync();
		var j      = JsonSerializer.Deserialize<HydrusFileMetadataResponse>(stream, HydrusOptions);
		return j;
	}

	public async Task<JsonNode> GetFileRelationshipsAsync(HydrusQuery q)
	{
		using var res = await Client.Request("/manage_file_relationships/get_file_relationships")
		                            .AddKeyValueQueryParams(q)
		                            .GetAsync();

		var stream = await res.GetStreamAsync();
		var j      = await JsonNode.ParseAsync(stream);

		return j;
	}

	public async Task<IFlurlResponse> GetFileAsync(HydrusQuery q)
	{
		var res = await Client.Request("/get_files/file")
		                      .AddKeyValueQueryParams(q)
		                      .GetAsync();

		return res;
	}

	public async Task<IFlurlResponse> GetFileThumbnailAsync(HydrusQuery q)
	{
		var res = await Client.Request("/get_files/thumbnail")
		                      .AddKeyValueQueryParams(q)
		                      .GetAsync();

		return res;
	}

	public async Task<IFlurlResponse> GetUrlInfoAsync(string url)
	{
		var res = await Client.Request("/add_urls/get_url_info")
		                      .SetQueryParams(new { url })
		                      .GetAsync();

		return res;
	}

	public async Task<IFlurlResponse> GetUrlFilesAsync(string url)
	{
		var res = await Client.Request("/add_urls/get_url_files")
		                      .SetQueryParams(new { url })
		                      .GetAsync();

		return res;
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