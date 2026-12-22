// Author: Deci | Project: SmartImage.Lib | Name: SizeExtrema.cs
// Date: 2026/12/06 @ 17:12:07

using System.Numerics;

namespace SmartImage.Lib.Images.Model;

public readonly record struct SizeExtrema : IEqualityOperators<SizeExtrema, SizeExtrema, bool>
{

	public SizeIm? Minimum { get; init; }

	public SizeIm? Maximum { get; init; }

	public SizeExtrema() { }

	public SizeExtrema(SizeIm minimum, SizeIm maximum)
	{
		Minimum = minimum;
		Maximum = maximum;
	}

	public static readonly SizeExtrema Inf = new(SizeIm.Minimum, SizeIm.Maximum);

	public bool Check(IDimensions img)
	{
		bool ok;
		var  minDimOk = true;
		var  maxDimOk = true;

		if (img is { HasDimensions: true }) {
			if (Minimum is { } ms) {
				var (critW, critH) = ms;
				minDimOk           = img.Width >= critW && img.Height >= critH;
			}

			if (Maximum is { } mxs) {
				var (critW, critH) = mxs;
				maxDimOk           = img.Width <= critW && img.Height <= critH;
			}
		}

		ok = minDimOk || maxDimOk;

		return ok;
	}

}