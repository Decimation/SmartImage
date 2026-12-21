// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileRelationship.cs
// Date: 2026/12/13 @ 13:12:58

using System.Text.Json;
using System.Text.Json.Nodes;

namespace SmartImage.Lib.Hydrus.Data;

public class HydrusFileRelationship
{

	[JPN("0")]
	public string[] PotentialDuplicates { get; set; }

	[JPN("1")]
	public string[] FalsePositives { get; set; }

	[JPN("3")]
	public string[] Alternates { get; set; }

	[JPN("8")]
	public string[] Duplicates { get; set; }

	[JPN("is_king")]
	public bool IsKing { get; set; }

	[JPN("king")]
	public string King { get; set; }

	[JPN("king_is_local")]
	public bool KingIsLocal { get; set; }

	[JPN("king_is_on_file_domain")]
	public bool KingIsOnFileDomain { get; set; }

	public static Dictionary<string, HydrusFileRelationship> Deserialize(JsonNode v)
	{
		var vs = v["file_relationships"];

#pragma warning disable IL2026
		var re = JsonSerializer.Deserialize<Dictionary<string, HydrusFileRelationship>>(vs.ToString(), HydrusClient.HydrusOptions);
#pragma warning restore IL2026

		return re;
	}

}