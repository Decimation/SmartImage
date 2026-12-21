// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileMetadataResponse.cs
// Date: 2026/12/21 @ 11:12:54

using System.Text.Json;

namespace SmartImage.Lib.Hydrus.Data;

/// <summary>
/// Response of <c>GET /get_files/file_metadata</c>.
/// </summary>
/// <remarks>
/// <a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#get_files_file_metadata">Hydrus API</a>
/// </remarks>
public class HydrusFileMetadataResponse
{

	/// <summary>
	/// The services object; omitted when <c>include_services_object=false</c>.
	/// Left untyped because the docs are inconsistent about its format here
	/// (see <see cref="HydrusService"/> for the <c>services_v2</c> format).
	/// </summary>
	[JPN("services")]
	public JsonElement? Services { get; set; }

	/// <summary>
	/// One entry per requested file, in request order.
	/// </summary>
	[JPN("metadata")]
	public HydrusFileMetadata[] Metadata { get; set; }

	[JPN("version")]
	public int? Version { get; set; }

	[JPN("hydrus_version")]
	public int? HydrusVersion { get; set; }

}