using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Flurl.Http;
using Flurl.Http.Configuration;

namespace SmartImage.Lib.Clients.Hydrus;

public class HydrusClient : INotifyPropertyChanged, IDisposable
{

	private const string HDR_HYDRUS_KEY = "Hydrus-Client-API-Access-Key";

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
				UrlEncodedSerializer = new HydrusSerializer()
			}
		};
	}

	public async Task<JsonNode> GetFileHashesAsync(string hash, string hashType = "sha256")
	{
		using var res = await Client.Request("/get_files/file_hashes")
		                            .SetQueryParams(new
		                            {
			                            hash,
			                            source_hash_type  = hashType,
			                            desired_hash_type = hash
		                            })
		                            .GetAsync();

		var stream = await res.GetStreamAsync();
		var j      = await JsonNode.ParseAsync(stream);
		return j;

	}

	public async Task<JsonNode> GetFileMetadataAsync(HydrusQuery q)
	{
		using var res = await Client.Request("/get_files/file_metadata")
		                            .AddHyQuery(q)
		                            .GetAsync();

		var stream = await res.GetStreamAsync();
		var j      = await JsonNode.ParseAsync(stream);
		return j;
	}

	public async Task<JsonNode> GetFileRelationshipsAsync(HydrusQuery q)
	{
		using var res = await Client.Request("/manage_file_relationships/get_file_relationships")
		                            .AddHyQuery(q)
		                            .GetAsync();

		var stream = await res.GetStreamAsync();
		var j      = await JsonNode.ParseAsync(stream);

		return j;
	}

	public async Task<IFlurlResponse> GetFileAsync(HydrusQuery q)
	{
		var res = await Client.Request("/get_files/file")
		                      .AddHyQuery(q)
		                      .GetAsync();

		return res;
	}

	public async Task<IFlurlResponse> GetFileThumbnailAsync(HydrusQuery q)
	{
		var res = await Client.Request("/get_files/thumbnail")
		                      .AddHyQuery(q)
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

public class HydrusSerializer : ISerializer
{

	public string Serialize(object obj)
	{
		return HydrusUtilities.HyEncode(obj);
	}

	public T Deserialize<T>(string s)
	{
		return HydrusUtilities.HyDecode<T>(s);
	}

	public T Deserialize<T>(Stream stream)
	{
		return HydrusUtilities.HyDecode<T>(stream);
	}

}