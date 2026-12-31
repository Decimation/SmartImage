// Author: Deci | Project: SmartImage.Lib | Name: ICryptoHash.cs
// Date: 2026/12/21 @ 14:12:09

using System.Security.Cryptography;
using SmartImage.Lib.Hydrus.Data;

namespace SmartImage.Lib.Images.Model;

/// <summary>
/// Describes a type with a cryptographic hash
/// </summary>
/// <example><see cref="SHA1"/>, <see cref="SHA256"/>, <see cref="SHA512"/>, <see cref="MD5"/></example>
public interface ICryptoHash
{
	[MN]
	byte[] CryptoHash { get; }

	[MNNW(true, nameof(CryptoHash))]
	bool HasCryptoHash => CryptoHash != null;

	HashType HashType { get; }

}