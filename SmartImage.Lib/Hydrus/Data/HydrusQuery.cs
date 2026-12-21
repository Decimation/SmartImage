// Author: Deci | Project: SmartImage.Lib | Name: HydrusQuery.cs
// Date: 2026/12/13 @ 13:12:55

using Flurl.Util;
using Kantan.Utilities;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Model;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using static System.Net.WebRequestMethods;

namespace SmartImage.Lib.Hydrus.Data;

/// <summary>
/// <code>
/// file_id: (selective, a numerical file id) <p />
///	file_ids: (selective, a list of numerical file ids) <p />
///	hash: (selective, a hexadecimal SHA256 hash) <p />
///	hashes: (selective, a list of hexadecimal SHA256 hashes) <p />
/// </code>
/// </summary>
public union HydrusQuery(HydrusFileIdQuery, HydrusFileHashQuery) : IKeyValueTuple
{

	public static HydrusQuery FromSearchQuery(SearchQuery q)
		=> FromHash(q.AllocImage);

	public static HydrusQuery FromHash(ICryptoHash q)
	{
		if (q.HasCryptoHash) {
			return new HydrusFileHashQuery(FormatHelper.ToString(q.CryptoHash));
		}

		throw new ArgumentException("Must have crypto hash", nameof(q));
	}

#region Operators

	public static implicit operator HydrusQuery(string hash) => new HydrusFileHashQuery(hash);

	public static implicit operator HydrusQuery(string[] hashes) => new HydrusFileHashQuery(hashes);

	public static implicit operator HydrusQuery(List<string> hashes) => new HydrusFileHashQuery(hashes);

	public static explicit operator string(HydrusQuery query) => query.ToString();

#endregion

#region Operators

	public static implicit operator HydrusQuery(long fileId) => new HydrusFileIdQuery(fileId);

	public static implicit operator HydrusQuery(long[] fileIds) => new HydrusFileIdQuery(fileIds);

	public static implicit operator HydrusQuery(List<long> fileIds) => new HydrusFileIdQuery(fileIds);

	public static explicit operator long(HydrusQuery query) => query switch
	{
		HydrusFileIdQuery { FileId: { } fileId } fileIdQuery => fileId,
		_ or HydrusFileHashQuery or null                     => throw new ArgumentOutOfRangeException(nameof(query))
	};

#endregion

	public IEnumerable<(string Name, object Value)> ToKeyValues()
	{
		return Value switch
		{
			IKeyValueTuple k => k.ToKeyValues(),
			_                => throw new ArgumentOutOfRangeException()
		};
	}

	public override string ToString()
	{
		return Value?.ToString();
	}

}