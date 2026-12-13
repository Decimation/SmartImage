// Author: Deci | Project: SmartImage.Lib | Name: SizeExtrema.cs
// Date: 2026/12/06 @ 17:12:07

using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Model;

namespace SmartImage.Lib.Images;

public readonly record struct SizeExtrema
{

	public SizeIS? Minimum { get; init; }

	public SizeIS? Maximum { get; init; }

	public SizeExtrema() { }

	public SizeExtrema(SizeIS minimum, SizeIS maximum)
	{
		Minimum = minimum;
		Maximum = maximum;
	}

	public static readonly SizeExtrema Inf = new(SizeIS.Minimum, SizeIS.Maximum);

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