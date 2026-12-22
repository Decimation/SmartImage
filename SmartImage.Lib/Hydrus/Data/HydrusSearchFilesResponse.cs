// Author: Deci | Project: SmartImage.Lib | Name: HydrusSearchFilesResponse.cs
// Date: 2026/12/22 @ 00:12:54

namespace SmartImage.Lib.Hydrus.Data;

public class HydrusSearchFilesResponse
{

	[CBN]
	public IEnumerable<long> FileIds { get; init; }

	[CBN]
	public IEnumerable<string> Hashes { get; init; }

	public override string ToString()
	{
		if (FileIds != null && FileIds.Any()) {
			return String.Join(',', FileIds);
		}

		if (Hashes != null && Hashes.Any()) {
			return String.Join(',', Hashes);
		}

		return $"{nameof(FileIds)}: {FileIds}, {nameof(Hashes)}: {Hashes}";
	}

}