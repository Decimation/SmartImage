// Author: Deci | Project: SmartImage.Lib | Name: AllocImage.cs
// Date: 2024/05/02 @ 10:05:55

// ReSharper disable InconsistentNaming

#pragma warning disable CS0168 // Variable is declared but never used

using CoenM.ImageHash;
using Microsoft.Extensions.Logging;
using Novus.FileTypes.Uni;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using Novus.Streams;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
using SmartImage.Lib.Model;

// ReSharper disable AsyncApostle.ConfigureAwaitHighlighting

namespace SmartImage.Lib.Images.Alloc;

/// <summary>
/// Represents an image dynamically loaded from a described source
/// <seealso cref="UniSource"/>
/// </summary>	
public class AllocImageStream : AllocImage, IEquatable<AllocImageStream>, ICryptoHash, ISourceTypeValidator<Stream>
{

	protected internal AllocImageStream(string value, AllocImageType type) : base(value, type) { }

#region

	public static bool IsValidType(object o, out Stream stream)
	{
		stream = o switch
		{
			MemoryStream ms => ms,
			Stream s        => s,
			_               => null
		};

		return stream is { CanRead: true };
	}

#endregion


#region Equality members

	public bool Equals(AllocImageStream other)
	{
		if (other is null)
			return false;

		if (ReferenceEquals(this, other))
			return true;

		return Equals(Value, other.Value);
	}

	public override bool Equals(object obj)
	{
		return ReferenceEquals(this, obj) || obj is AllocImageStream other && Equals(other);
	}

	public override int GetHashCode()
	{
		return (Value != null ? Value.GetHashCode() : 0);
	}

	public static bool operator ==(AllocImageStream left, AllocImageStream right)
		=> Equals(left, right);

	public static bool operator !=(AllocImageStream left, AllocImageStream right)
		=> !Equals(left, right);

#endregion

}

