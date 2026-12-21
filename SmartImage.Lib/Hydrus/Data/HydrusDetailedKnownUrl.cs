// Author: Deci | Project: SmartImage.Lib | Name: HydrusDetailedKnownUrl.cs
// Date: 2026/12/21 @ 11:12:38

namespace SmartImage.Lib.Hydrus.Data;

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