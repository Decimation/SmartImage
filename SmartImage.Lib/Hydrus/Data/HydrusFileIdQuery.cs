// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileIdQuery.cs
// Date: 2026/12/13 @ 14:12:03

using SmartImage.Lib.Model;
using System.Numerics;
using static System.Net.WebRequestMethods;

namespace SmartImage.Lib.Hydrus.Data;

public readonly record struct HydrusFileIdQuery : IEqualityComparer<HydrusFileIdQuery>, IEqualityOperators<HydrusFileIdQuery, HydrusFileIdQuery, bool>,
                                                  IKeyValueTuple
{

	public long? FileId { get; init; }

	public IEnumerable<long> FileIds { get; init; }

	[MNNW(true, nameof(FileIds))]
	public bool HasMultiple => FileIds != null && FileIds.Any();

	public HydrusFileIdQuery(long? fileId)
	{
		FileId = fileId;
	}

	public HydrusFileIdQuery(IEnumerable<long> fileIds)
	{
		FileIds = fileIds;
	}

#region Operators

	public static implicit operator HydrusFileIdQuery(long fileId) => new(fileId);

	public static implicit operator HydrusFileIdQuery(long[] fileIds) => new(fileIds);

	public static implicit operator HydrusFileIdQuery(List<long> fileIds) => new(fileIds);

	public static implicit operator long?(HydrusFileIdQuery query) => query.FileId;

	public static implicit operator List<long>(HydrusFileIdQuery query) => [.. query.FileIds];

#endregion

	public bool Equals(HydrusFileIdQuery x, HydrusFileIdQuery y) => x.FileId == y.FileId && Equals(x.FileIds, y.FileIds);

	public int GetHashCode(HydrusFileIdQuery obj) => HashCode.Combine(obj.FileId, obj.FileIds);

	public override string ToString()
	{
		return $"{nameof(FileId)}: {FileId}, {nameof(FileIds)}: {FileIds}";
	}

	public IEnumerable<(string Name, object Value)> ToKeyValues()
	{
		if (FileId.HasValue) {
			return [("file_id", FileId.Value)];
		}

		if (HasMultiple) {
			return [("file_ids", String.Join(',', FileIds))];
		}


		return [(null, null)];
	}

}