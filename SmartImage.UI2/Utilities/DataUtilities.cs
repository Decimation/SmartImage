// Author: Deci | Project: SmartImage.UI2 | Name: DataUtilities.cs
// Date: 2026/11/28 @ 21:11:08

using System;
using System.Globalization;

namespace SmartImage.UI2.Utilities;

internal static class DataUtilities
{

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