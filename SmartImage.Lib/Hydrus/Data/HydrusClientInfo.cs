// Author: Deci | Project: SmartImage.Lib | Name: HydrusClientInfo.cs
// Date: 2026/12/21 @ 21:12:30

namespace SmartImage.Lib.Hydrus.Data;

public class HydrusClientInfo
{

	public string BootId { get; }

	public double BootTime { get; }

	public bool CurrentlyIdle { get; }

	public override string ToString()
	{
		return $"{nameof(BootId)}: {BootId}, {nameof(BootTime)}: {BootTime}, {nameof(CurrentlyIdle)}: {CurrentlyIdle}";
	}

}