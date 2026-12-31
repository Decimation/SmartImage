// Author: Deci | Project: SmartImage.Lib | Name: HashExtensions.cs
// Date: 2026/08/01 @ 00:08:31

using System.Security.Cryptography;
using CoenM.ImageHash;
using CoenM.ImageHash.HashAlgorithms;
using Kantan.Utilities;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Images.Model;

namespace SmartImage.Lib.Images;

public static class HashUtilities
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

	extension(HashType type)
	{

		public byte[] HashData(HashDataSource src) => src.HashData(type);

		public string HashDataString(HashDataSource src) => FormatHelper.ToString(type.HashData(src));

	}

}

public union HashDataSource(byte[], Stream)
{

	public byte[] HashData(HashType h)
	{
		return this switch
		{
			byte[] b => HashDataFromBytesLookup[h](b),
			Stream s => HashDataFromStreamLookup[h](s),
			_        => null
		};
	}


	public static readonly Dictionary<HashType, Func<byte[], byte[]>> HashDataFromBytesLookup = new()
	{
		[HashType.Sha256] = SHA256.HashData,
		[HashType.Sha1]   = SHA1.HashData,
		[HashType.Sha512] = SHA512.HashData,
		[HashType.Md5]    = MD5.HashData,
		[HashType.None]   = static _ => null
	};

	public static readonly Dictionary<HashType, Func<Stream, byte[]>> HashDataFromStreamLookup = new()
	{
		[HashType.Sha256] = SHA256.HashData,
		[HashType.Sha1]   = SHA1.HashData,
		[HashType.Sha512] = SHA512.HashData,
		[HashType.Md5]    = MD5.HashData,
		[HashType.None]   = static _ => null
	};

}