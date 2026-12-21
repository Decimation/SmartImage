// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileHashQuery.cs
// Date: 2026/12/13 @ 14:12:06

using System.Numerics;
using SmartImage.Lib.Model;
using static System.Net.WebRequestMethods;

namespace SmartImage.Lib.Hydrus.Data;

public readonly record struct HydrusFileHashQuery : IEqualityComparer<HydrusFileHashQuery>, IEqualityOperators<HydrusFileHashQuery, HydrusFileHashQuery, bool>,
                                                    IKeyValueTuple
{

	public string Hash { get; init; }

	public IEnumerable<string> Hashes { get; init; }

	[MNNW(true, nameof(Hashes))]
	public bool HasMultiple => Hashes != null && Hashes.Any();

	public HydrusFileHashQuery(string hash)
	{
		Hash = hash;
	}

	public HydrusFileHashQuery(IEnumerable<string> hashes)
	{
		Hashes = hashes;
	}

#region Operators

	public static implicit operator HydrusFileHashQuery(string hash) => new(hash);

	public static implicit operator HydrusFileHashQuery(string[] hashes) => new(hashes);

	public static implicit operator HydrusFileHashQuery(List<string> hashes) => new(hashes);

	public static implicit operator string(HydrusFileHashQuery query) => query.ToString();

#endregion

	public bool Equals(HydrusFileHashQuery x, HydrusFileHashQuery y) => x.Hash == y.Hash && Equals(x.Hashes, y.Hashes);

	public int GetHashCode(HydrusFileHashQuery obj) => HashCode.Combine(obj.Hash, obj.Hashes);

	public override string ToString()
	{
		return HasMultiple ? String.Join(',', Hashes) : Hash;
	}

	public IEnumerable<(string Name, object Value)> ToKeyValues()
	{
		if (!String.IsNullOrWhiteSpace(Hash)) {
			return [("hash", Hash)];
		}

		if (Hashes != null && Hashes.Any()) {
			return [("hashes", String.Join(',', Hashes))];

			// return ("hashes", $"[{Url.Encode(String.Join(", ", Hashes), true)}]");
		}

		return [(null, null)];
	}

}