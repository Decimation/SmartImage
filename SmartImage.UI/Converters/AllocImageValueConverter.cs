using System;
using System.Globalization;
using Avalonia.Data.Converters;
using SmartImage.Lib.Images.Alloc;
using SmartImage.UI2.Utilities;

namespace SmartImage.UI2.Converters;

/// <summary>
/// Converts an <see cref="IAllocImage"/> into an <see cref="AllocImageLoader"/> key for
/// <c>AdvancedImage.Source</c>; decoding and caching are handled by the loader pipeline.
/// </summary>
public class AllocImageValueConverter : IValueConverter
{

	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		return value is IAllocImage { HasSource: true } allocImg ? AllocImageLoader.GetKey(allocImg) : null;
	}

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		return default;
	}

}
