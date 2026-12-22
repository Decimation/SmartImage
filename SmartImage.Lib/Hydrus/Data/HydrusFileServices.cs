// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileServices.cs
// Date: 2026/12/21 @ 11:12:21

namespace SmartImage.Lib.Hydrus.Data;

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

	public override string ToString()
	{
		return $"{nameof(Current)}: {Current}, {nameof(Deleted)}: {Deleted}";
	}

}