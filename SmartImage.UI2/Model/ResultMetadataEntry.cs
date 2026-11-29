// Author: Deci | Project: SmartImage.UI2 | Name: ResultMetadataEntry.cs
// Date: 2026/11/28 @ 21:11:07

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
	}

	public string Name { get; init; }

	public string Value { get; init; }

	public void Deconstruct(out string name, out string value)
	{
		name  = this.Name;
		value = this.Value;
	}

}