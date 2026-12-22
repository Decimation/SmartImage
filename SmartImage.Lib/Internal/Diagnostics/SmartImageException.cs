#nullable enable

namespace SmartImage.Lib.Internal.Diagnostics;

public class SmartImageException : Exception
{

	public SmartImageException() { }

	public SmartImageException(string? message) : base(message) { }

}