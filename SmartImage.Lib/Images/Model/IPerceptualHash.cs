// Author: Deci | Project: SmartImage.Lib | Name: IPerceptualHash.cs
// Date: 2024/11/13 @ 16:11:29

namespace SmartImage.Lib.Images.Model;

/// <summary>
/// Describes a type with a perceptual hash
/// </summary>
public interface IPerceptualHash
{
	ulong? PerceptualHash { get; }

	[MNNW(true, nameof(PerceptualHash), nameof(PerceptualHash.Value))]
	bool HasPerceptualHash => PerceptualHash is not null;
}