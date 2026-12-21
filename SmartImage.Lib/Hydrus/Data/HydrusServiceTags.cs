// Author: Deci | Project: SmartImage.Lib | Name: HydrusServiceTags.cs
// Date: 2026/12/21 @ 11:12:28

namespace SmartImage.Lib.Hydrus.Data;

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