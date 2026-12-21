// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileMetadata.cs
// Date: 2026/12/13

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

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

	public static HydrusFileMetadataResponse Deserialize(JsonNode v)
	{
#pragma warning disable IL2026
		var re = JsonSerializer.Deserialize<HydrusFileMetadataResponse>(v.ToString(), HydrusClient.HydrusOptions);
#pragma warning restore IL2026

		return re;
	}

}

public class HydrusFileHashResponse
{

	public Dictionary<string, string> Hashes { get; set; }

	[JPN("version")]
	public int? Version { get; set; }

	[JPN("hydrus_version")]
	public int? HydrusVersion { get; set; }

}

/// <summary>
/// A single file's metadata.
/// </summary>
/// <remarks>
/// Depending on the request, only a subset of fields is populated:
/// <list type="bullet">
/// <item>Unknown hash (without <c>create_new_file_ids</c>): only <see cref="Hash"/>; <see cref="FileId"/> is <c>null</c></item>
/// <item><c>only_return_identifiers</c>: <see cref="FileId"/>, <see cref="Hash"/></item>
/// <item><c>only_return_basic_information</c>: identifiers, size, mime/filetype, ext, dimensions,
/// duration, audio, frames, words (+ <see cref="Blurhash"/> with <c>include_blurhash</c>)</item>
/// </list>
/// Timestamps are integers by default, or floats with <c>include_milliseconds=true</c>; they are typed as <see cref="double"/>.
/// </remarks>
public class HydrusFileMetadata
{

#region Identifiers

	/// <summary>
	/// <c>null</c> for hashes the client has never seen.
	/// </summary>
	[JPN("file_id")]
	public long? FileId { get; set; }

	/// <summary>
	/// SHA256 hex.
	/// </summary>
	[JPN("hash")]
	public string Hash { get; set; }

#endregion

#region Basic information

	/// <summary>
	/// Bytes.
	/// </summary>
	[JPN("size")]
	public long? Size { get; set; }

	[JPN("mime")]
	public string Mime { get; set; }

	[JPN("filetype_forced")]
	public bool? FiletypeForced { get; set; }

	/// <summary>
	/// Only present when <see cref="FiletypeForced"/> is <c>true</c>.
	/// </summary>
	[JPN("original_mime")]
	public string OriginalMime { get; set; }

	[JPN("filetype_human")]
	public string FiletypeHuman { get; set; }

	[JPN("filetype_enum")]
	public int? FiletypeEnum { get; set; }

	/// <summary>
	/// e.g. <c>.jpg</c>
	/// </summary>
	[JPN("ext")]
	public string Ext { get; set; }

	[JPN("width")]
	public int? Width { get; set; }

	[JPN("height")]
	public int? Height { get; set; }

	/// <summary>
	/// Milliseconds.
	/// </summary>
	[JPN("duration")]
	public double? Duration { get; set; }

	[JPN("has_audio")]
	public bool? HasAudio { get; set; }

	[JPN("num_frames")]
	public int? NumFrames { get; set; }

	[JPN("num_words")]
	public int? NumWords { get; set; }

	/// <summary>
	/// Base-83 blurhash; only for files with thumbnails.
	/// </summary>
	[JPN("blurhash")]
	public string Blurhash { get; set; }

#endregion

#region Full information

	/// <summary>
	/// Only for files hydrus generates thumbnails for.
	/// </summary>
	[JPN("thumbnail_width")]
	public int? ThumbnailWidth { get; set; }

	/// <inheritdoc cref="ThumbnailWidth"/>
	[JPN("thumbnail_height")]
	public int? ThumbnailHeight { get; set; }

	/// <summary>
	/// Not present for non-images.
	/// </summary>
	[JPN("pixel_hash")]
	public string PixelHash { get; set; }

	[JPN("time_modified")]
	public double? TimeModified { get; set; }

	/// <summary>
	/// Keyed by <c>local</c> or a domain (e.g. <c>somebooru.org</c>).
	/// </summary>
	[JPN("time_modified_details")]
	public Dictionary<string, double> TimeModifiedDetails { get; set; }

	/// <summary>
	/// Not present for inbox files.
	/// </summary>
	[JPN("time_archived")]
	public double? TimeArchived { get; set; }

	[JPN("file_services")]
	public HydrusFileServices FileServices { get; set; }

	/// <summary>
	/// IPFS service key → multihash.
	/// </summary>
	[JPN("ipfs_multihashes")]
	public Dictionary<string, string> IpfsMultihashes { get; set; }

	[JPN("is_inbox")]
	public bool? IsInbox { get; set; }

	[JPN("is_local")]
	public bool? IsLocal { get; set; }

	/// <summary>
	/// In the trash, but still on disk.
	/// </summary>
	[JPN("is_trashed")]
	public bool? IsTrashed { get; set; }

	/// <summary>
	/// In the trash or fully deleted.
	/// </summary>
	[JPN("is_deleted")]
	public bool? IsDeleted { get; set; }

	[JPN("has_exif")]
	public bool? HasExif { get; set; }

	[JPN("has_xmp")]
	public bool? HasXmp { get; set; }

	[JPN("has_iptc")]
	public bool? HasIptc { get; set; }

	[JPN("has_human_readable_embedded_metadata")]
	public bool? HasHumanReadableEmbeddedMetadata { get; set; }

	[JPN("has_software_source")]
	public bool? HasSoftwareSource { get; set; }

	[JPN("has_icc_profile")]
	public bool? HasIccProfile { get; set; }

	[JPN("has_transparency")]
	public bool? HasTransparency { get; set; }

	[JPN("known_urls")]
	public string[] KnownUrls { get; set; }

	/// <summary>
	/// Only with <c>detailed_url_information=true</c>.
	/// </summary>
	[JPN("detailed_known_urls")]
	public HydrusDetailedKnownUrl[] DetailedKnownUrls { get; set; }

	/// <summary>
	/// Rating service key → value. Like/dislike: <c>null</c>/<c>true</c>/<c>false</c>;
	/// numerical: <c>null</c>/int; inc/dec: int.
	/// </summary>
	[JPN("ratings")]
	public Dictionary<string, JsonElement> Ratings { get; set; }

	/// <summary>
	/// Tag service key → tags.
	/// </summary>
	[JPN("tags")]
	public Dictionary<string, HydrusServiceTags> Tags { get; set; }

	/// <summary>
	/// Note name → text; only with <c>include_notes=true</c>.
	/// </summary>
	[JPN("notes")]
	public Dictionary<string, string> Notes { get; set; }

	[JPN("file_viewing_statistics")]
	public HydrusFileViewingStatistic[] FileViewingStatistics { get; set; }

#endregion

	[JsonIgnore]
	public bool IsKnown => FileId.HasValue;

	public override string ToString()
	{
		return $"{FileId} | {Hash} | {Mime} | {Width}x{Height}";
	}

}

public class HydrusFileServices
{

	/// <summary>
	/// File service key → import info.
	/// </summary>
	[JPN("current")]
	public Dictionary<string, HydrusFileServiceTimes> Current { get; set; }

	/// <summary>
	/// File service key → deletion info.
	/// </summary>
	[JPN("deleted")]
	public Dictionary<string, HydrusFileServiceTimes> Deleted { get; set; }

}

public class HydrusFileServiceTimes
{

	/// <remarks>May be <c>null</c> in rare cases.</remarks>
	[JPN("time_imported")]
	public double? TimeImported { get; set; }

	/// <summary>
	/// Only for <see cref="HydrusFileServices.Deleted"/>.
	/// </summary>
	/// <remarks>May be <c>null</c> in rare cases.</remarks>
	[JPN("time_deleted")]
	public double? TimeDeleted { get; set; }

}

public class HydrusServiceTags
{

	/// <summary>
	/// Status (<see cref="HydrusTagStatus"/> as string, e.g. <c>"0"</c>) → tags, as stored.
	/// </summary>
	[JPN("storage_tags")]
	public Dictionary<string, string[]> StorageTags { get; set; }

	/// <summary>
	/// Status → tags, after siblings and parents are applied. For display only.
	/// </summary>
	[JPN("display_tags")]
	public Dictionary<string, string[]> DisplayTags { get; set; }

	public string[] GetStorageTags(HydrusTagStatus status)
		=> Get(StorageTags, status);

	public string[] GetDisplayTags(HydrusTagStatus status)
		=> Get(DisplayTags, status);

	private static string[] Get(Dictionary<string, string[]> d, HydrusTagStatus status)
	{
		if (d != null && d.TryGetValue(((int) status).ToString(), out var tags)) {
			return tags;
		}

		return [];
	}

}

public enum HydrusTagStatus
{

	Current    = 0,
	Pending    = 1,
	Deleted    = 2,
	Petitioned = 3,

}

public class HydrusFileViewingStatistic
{

	[JPN("canvas_type")]
	public HydrusCanvasType CanvasType { get; set; }

	[JPN("canvas_type_pretty")]
	public string CanvasTypePretty { get; set; }

	[JPN("views")]
	public int Views { get; set; }

	/// <summary>
	/// Seconds.
	/// </summary>
	[JPN("viewtime")]
	public double Viewtime { get; set; }

	[JPN("last_viewed_timestamp")]
	public double? LastViewedTimestamp { get; set; }

}

public enum HydrusCanvasType
{

	MediaViewer   = 0,
	PreviewViewer = 1,
	ClientApi     = 4,

}

public class HydrusDetailedKnownUrl
{

	[JPN("normalised_url")]
	public string NormalisedUrl { get; set; }

	[JPN("url_type")]
	public HydrusUrlType UrlType { get; set; }

	[JPN("url_type_string")]
	public string UrlTypeString { get; set; }

	[JPN("match_name")]
	public string MatchName { get; set; }

	[JPN("can_parse")]
	public bool CanParse { get; set; }

}

public enum HydrusUrlType
{

	Post      = 0,
	File      = 2,
	Gallery   = 3,
	Watchable = 4,
	Unknown   = 5,

}