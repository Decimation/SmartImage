// Author: Deci | Project: SmartImage.UI2 | Name: ResultMetadataEntry.cs
// Date: 2026/11/28 @ 21:11:07

using System;
using SmartImage.Lib.Images;
using SmartImage.Lib.Utilities;

namespace SmartImage.UI2.Model;

/// <summary>
/// A single name/value metadata row.
/// </summary>
public sealed record ResultMetadataEntry
{

	/// <summary>
	/// A single name/value metadata row.
	/// </summary>
	public ResultMetadataEntry(string Name, string Value)
	{
		this.Name  = Name;
		this.Value = Value;
		Link       = TryGetLink(Value);
	}

	public string Name { get; init; }

	public string Value { get; init; }

	/// <summary>
	/// <see cref="Value"/> as a navigable web link, if it is one.
	/// </summary>
	public Uri? Link { get; init; }

	public bool IsLink => Link != null;

	private static Uri? TryGetLink(string? value)
	{
		if (Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
		    && (HttpDataUtilities.HttpSchemes.Contains(uri.Scheme))) {
			return uri;
		}

		return null;
	}

	public void Deconstruct(out string name, out string value)
	{
		name  = Name;
		value = Value;
	}

}