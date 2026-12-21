// Author: Deci | Project: SmartImage.Lib | Name: HashExtensions.cs
// Date: 2026/08/01 @ 00:08:31

using System.Security.Cryptography;
using CoenM.ImageHash;
using CoenM.ImageHash.HashAlgorithms;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Model;

namespace SmartImage.Lib.Utilities;

public static class HashExtensions
{

	public static IImageHash PHasher { get; set; } = new PerceptualHash();

	extension(CompareHash)
	{

		public static double? Calculate(IPerceptualHash a, IPerceptualHash b)
		{
			if (a.PerceptualHash is { } ah && b.PerceptualHash is { } bh) {

				return CompareHash.Similarity(ah, bh);
			}

			return null;
		}

	}

	extension(HashType h)
	{

		public byte[] HashData(byte[] b)
		{
			return HashLookupMap[h](b);
		}

	}

	public static readonly Dictionary<HashType, Func<byte[], byte[]>> HashLookupMap = new()
	{
		[HashType.Sha256] = SHA256.HashData,
		[HashType.Sha1]   = SHA1.HashData,
		[HashType.Sha512] = SHA512.HashData,
		[HashType.Md5]    = MD5.HashData,
		[HashType.None]   = static _ => null
	};

}