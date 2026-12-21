// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileHashResponse.cs
// Date: 2026/12/21 @ 11:12:06

namespace SmartImage.Lib.Hydrus.Data;

public class HydrusFileHashResponse
{

	public Dictionary<string, string> Hashes { get; set; }

	[JPN("version")]
	public int? Version { get; set; }

	[JPN("hydrus_version")]
	public int? HydrusVersion { get; set; }

}