// Author: Deci | Project: SmartImage.Lib | Name: HydrusClient.Http.cs
// Date: 2026/12/21 @ 12:12:52

using System.Text.Json;
using System.Text.Json.Serialization;
using Kantan.Net.Utilities;
using SmartImage.Lib.NetData.Utilities;

namespace SmartImage.Lib.Hydrus;

public partial class HydrusClient
{

#region Urls

	internal static readonly Url Url_GetFiles = "get_files";

	internal static readonly Url Url_AddUrls = "add_urls";

	internal static readonly Url Url_ManageFileRelationships = "manage_file_relationships";
	internal static readonly Url Url_ManageCookies           = "manage_cookies";

#endregion

	internal static readonly JsonSerializerOptions HydrusOptions = new(HttpDataUtilities.DefaultSerializerOptions)
	{
		PropertyNamingPolicy   = JsonNamingPolicy.SnakeCaseLower,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
		IncludeFields          = true
	};

	internal const string HDR_HYDRUS_KEY = "Hydrus-Client-API-Access-Key";

	public const string API_URL_DEFAULT = "https://127.0.0.1:45871/";

}