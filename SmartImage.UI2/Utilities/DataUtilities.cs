// Author: Deci | Project: SmartImage.UI2 | Name: DataUtilities.cs
// Date: 2026/11/28 @ 21:11:08

using System;
using System.Globalization;

namespace SmartImage.UI2.Utilities;

internal static class DataUtilities
{

	internal static string FormatBytes(long bytes)
	{
		string[] units = ["B", "KB", "MB", "GB"];
		double   size  = bytes;
		int      i     = 0;

		while (size >= 1024 && i < units.Length - 1) {
			size /= 1024;
			i++;
		}

		return $"{size:0.##} {units[i]}";
	}

	internal static string? PrettyPrint(object? value)
	{
		var str = value switch
		{
			null           => null,
			string s       => s,
			IFormattable f => f.ToString(null, CultureInfo.CurrentCulture),
			_              => value.ToString()
		};
		return str;
	}

}