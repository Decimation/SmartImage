// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileServiceTimes.cs
// Date: 2026/12/21 @ 11:12:25

namespace SmartImage.Lib.Hydrus.Data;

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

	public override string ToString()
	{
		return $"{nameof(TimeImported)}: {TimeImported}, {nameof(TimeDeleted)}: {TimeDeleted}";
	}

}