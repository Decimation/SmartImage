// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileHashQuery.cs
// Date: 2026/12/13 @ 14:12:06

using System.Numerics;

namespace SmartImage.Lib.Clients.Hydrus;

public readonly record struct HydrusFileHashQuery : IEqualityComparer<HydrusFileHashQuery>, IEqualityOperators<HydrusFileHashQuery, HydrusFileHashQuery, bool>
{

	public string Hash { get; init; }

	public IEnumerable<string> Hashes { get; init; }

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

#endregion

	public bool Equals(HydrusFileHashQuery x, HydrusFileHashQuery y) => x.Hash == y.Hash && Equals(x.Hashes, y.Hashes);

	public int GetHashCode(HydrusFileHashQuery obj) => HashCode.Combine(obj.Hash, obj.Hashes);

	public override string ToString()
	{
		return $"{nameof(Hash)}: {Hash}, {nameof(Hashes)}: {Hashes}";
	}

}