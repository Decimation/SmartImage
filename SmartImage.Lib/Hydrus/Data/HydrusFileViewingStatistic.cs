// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileViewingStatistic.cs
// Date: 2026/12/21 @ 11:12:34

namespace SmartImage.Lib.Hydrus.Data;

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