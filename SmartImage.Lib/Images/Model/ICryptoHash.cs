// Author: Deci | Project: SmartImage.Lib | Name: ICryptoHash.cs
// Date: 2026/12/21 @ 14:12:09

using SmartImage.Lib.Hydrus.Data;

namespace SmartImage.Lib.Images.Model;

#pragma warning disable CS0168
public interface ICryptoHash
{

	byte[] CryptoHash { get; }

	bool HasCryptoHash { get; }

	HashType HashType { get; }

}