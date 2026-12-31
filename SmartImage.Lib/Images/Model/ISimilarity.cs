// Author: Deci | Project: SmartImage.Lib | Name: ISimilarity.cs
// Date: 2024/11/13 @ 16:11:26

using CoenM.ImageHash;

namespace SmartImage.Lib.Images.Model;

/// <summary>
/// Describes a type with a similarity value relative to a <see cref="IPerceptualHash"/> implementor (e.g., <see cref="SearchQuery"/>)
/// </summary>
public interface ISimilarity
{

	double? Similarity { get; set; }

	[MNNW(true, nameof(Similarity))]
	bool HasSimilarity => Similarity is not null;

	bool TryCalculateSimilarity(IPerceptualHash hashable)
	{
		if (this is IPerceptualHash h) {
			Similarity = CompareHash.Calculate(h, hashable);
		}

		return HasSimilarity;
	}

	/// <summary>
	/// Scalar for <see cref="ISimilarity.Similarity"/> when implementing <see cref="ISimilarity"/>
	/// </summary>
	public const double SIMILARITY_SCORE_SCALAR = 0.66D;

}