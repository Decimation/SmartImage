// Author: Deci | Project: SmartImage.Lib | Name: HydrusQuery.cs
// Date: 2026/12/13 @ 13:12:55

using System.Text.Json.Nodes;

namespace SmartImage.Lib.Clients.Hydrus;

/// <summary>
/// <code>
/// file_id: (selective, a numerical file id) <p />
///	file_ids: (selective, a list of numerical file ids) <p />
///	hash: (selective, a hexadecimal SHA256 hash) <p />
///	hashes: (selective, a list of hexadecimal SHA256 hashes) <p />
/// </code>
/// </summary>
public union HydrusQuery(HydrusFileIdQuery, HydrusFileHashQuery)
{

#region Operators

	public static implicit operator HydrusQuery(string hash) => new(hash);

	public static implicit operator HydrusQuery(string[] hashes) => new(hashes);

	public static implicit operator HydrusQuery(List<string> hashes) => new(hashes);

#endregion

#region Operators

	public static implicit operator HydrusQuery(long fileId) => new(fileId);

	public static implicit operator HydrusQuery(long[] fileIds) => new(fileIds);

	public static implicit operator HydrusQuery(List<long> fileIds) => new(fileIds);

#endregion

}