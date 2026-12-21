// Author: Deci | Project: SmartImage.Lib | Name: HydrusService.cs
// Date: 2026/12/13

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SmartImage.Lib.Hydrus.Data;

/// <summary>
/// An entry of <em>The Services Object</em> (<c>services_v2</c>).
/// </summary>
/// <remarks>
/// <a href="https://hydrusnetwork.github.io/hydrus/developer_api.html#services_object">Hydrus API</a>
/// </remarks>
public class HydrusService
{

	/// <summary>
	/// Display name; user-mutable, do not persist.
	/// </summary>
	[JPN("name")]
	public string Name { get; set; }

	/// <summary>
	/// Stable hex identifier.
	/// </summary>
	[JPN("service_key")]
	public string ServiceKey { get; set; }

	[JPN("type")]
	public HydrusServiceType Type { get; set; }

	[JPN("type_pretty")]
	public string TypePretty { get; set; }

	#region Rating services

	/// <summary>
	/// Rating colours, keyed by state: <c>like</c>, <c>dislike</c>, <c>mixed</c>, <c>null</c>.
	/// </summary>
	[JPN("colours")]
	public Dictionary<string, HydrusServiceColour> Colours { get; set; }

	/// <summary>
	/// Named shape (e.g. <c>circle</c>, <c>fat star</c>, <c>heart</c>), or <c>svg</c>
	/// (fetch via <c>/get_service_rating_svg</c>).
	/// </summary>
	[JPN("star_shape")]
	public string StarShape { get; set; }

	[JPN("show_in_thumbnail")]
	public bool? ShowInThumbnail { get; set; }

	[JPN("show_in_thumbnail_even_when_null")]
	public bool? ShowInThumbnailEvenWhenNull { get; set; }

	#endregion

	#region Numerical rating services

	/// <summary>
	/// Whether <see cref="MinStars"/> is 0.
	/// </summary>
	[JPN("allows_zero")]
	public bool? AllowsZero { get; set; }

	/// <summary>
	/// 0 or 1.
	/// </summary>
	[JPN("min_stars")]
	public int? MinStars { get; set; }

	/// <summary>
	/// 1 to 20.
	/// </summary>
	[JPN("max_stars")]
	public int? MaxStars { get; set; }

	#endregion

	[JsonIgnore]
	public bool IsRatingService => Type is HydrusServiceType.LocalRatingNumerical
		                               or HydrusServiceType.LocalRatingLike
		                               or HydrusServiceType.LocalRatingIncDec;

	[JsonIgnore]
	public bool IsSvgStarShape => StarShape == "svg";

	/// <summary>
	/// Deserializes the <c>services_v2</c> list from a <c>/get_services</c> response.
	/// </summary>
	public static HydrusService[] Deserialize(JsonNode v)
	{
		var vs = v["services_v2"];

#pragma warning disable IL2026
		var re = JsonSerializer.Deserialize<HydrusService[]>(vs.ToString(), HydrusClient.HydrusOptions);
#pragma warning restore IL2026

		return re;
	}

	public override string ToString()
	{
		return $"{Name} ({TypePretty}) [{ServiceKey}]";
	}

}

public class HydrusServiceColour
{

	[JPN("brush")]
	public string Brush { get; set; }

	[JPN("pen")]
	public string Pen { get; set; }

}

/// <summary>
/// Hydrus service <c>type</c> values. These never change.
/// </summary>
public enum HydrusServiceType
{

	TagRepository = 0,
	FileRepository = 1,

	/// <summary>e.g. "my files"</summary>
	LocalFileDomain = 2,

	/// <summary>e.g. "my tags"</summary>
	LocalTagDomain = 5,

	/// <summary>Several stars</summary>
	LocalRatingNumerical = 6,

	/// <summary>On/off</summary>
	LocalRatingLike = 7,

	/// <summary>Union of all tag services</summary>
	AllKnownTags = 10,

	/// <summary>Union of all file services and files seen in tag services</summary>
	AllKnownFiles = 11,

	/// <summary>Ignore</summary>
	LocalBooru = 12,

	Ipfs = 13,
	Trash = 14,

	/// <summary>All files on disk: combined local file domains + updates + trash</summary>
	HydrusLocalFileStorage = 15,

	FileNotes = 17,
	ClientApi = 18,

	/// <summary>Ignore</summary>
	DeletedFromAnywhere = 19,

	/// <summary>File domain for repository update files</summary>
	LocalUpdates = 20,

	/// <summary>Union of local file domains</summary>
	CombinedLocalFileDomains = 21,

	/// <summary>Positive integer rating</summary>
	LocalRatingIncDec = 22,

	ServerAdministration = 99,

}
