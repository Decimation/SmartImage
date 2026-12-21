// Author: Deci | Project: SmartImage.Lib | Name: HashType.cs
// Date: 2026/12/21 @ 13:12:41

using System.Security.Cryptography;

namespace SmartImage.Lib.Hydrus.Data;

public enum HashType
{

	None = 0,

	/// <summary>
	/// <see cref="SHA256"/>
	/// </summary>
	Sha256,

	/// <summary>
	/// <see cref="MD5"/>
	/// </summary>
	Md5,

	/// <summary>
	/// <see cref="SHA1"/>
	/// </summary>
	Sha1,

	/// <summary>
	/// <see cref="SHA512"/>
	/// </summary>
	Sha512

}