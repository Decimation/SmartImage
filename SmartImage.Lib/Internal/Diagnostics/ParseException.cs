// Author: Deci | Project: SmartImage.Lib | Name: ParseException.cs
// Date: 2026/12/21 @ 22:12:52

#nullable enable
namespace SmartImage.Lib.Internal.Diagnostics;

public class ParseException : Exception
{

	[CA($"{nameof(val)}: null => halt")]
	public static void ThrowIfNull<T>([CBN] T? val, [CAE(nameof(val))] string? cae = null)
	{
		throw new ParseException($"Type {nameof(T)} parse failed");

	}

	public ParseException(string? message = null) : base(message) { }

}