// ReSharper disable RedundantUsingDirective.Global

#region Aliases

global using SizeVdS2 = Kantan.Numeric.SizeVariadic<short>;
global using SizeVdS4 = Kantan.Numeric.SizeVariadic<int>;
global using SizeVdS8 = Kantan.Numeric.SizeVariadic<long>;
global using SizeVdF4 = Kantan.Numeric.SizeVariadic<float>;
global using SizeVdF8 = Kantan.Numeric.SizeVariadic<double>;
global using SizeIm = SixLabors.ImageSharp.Size;

#endregion

using SixLabors.ImageSharp.Processing;
using Kantan.Text;

namespace SmartImage.Lib.Images;

public static partial class ImageUtilities
{

	public static readonly SizeIm SizeImMin = new(Int32.MinValue, Int32.MinValue);

	public static readonly SizeIm SizeImMax = new(Int32.MaxValue, Int32.MaxValue);

	extension(SizeIm cs)
	{

		public SizeIm ResizeByFactor(SizeIm newSize)
		{
			int origWidth  = cs.Width;
			int origHeight = cs.Height;

			double widthRatio  = (double) newSize.Width  / origWidth;
			double heightRatio = (double) newSize.Height / origHeight;
			double scale       = Math.Min(widthRatio, heightRatio);

			int newWidth  = (int) (origWidth  * scale);
			int newHeight = (int) (origHeight * scale);

			return new SizeIm(newWidth, newHeight);
		}

	}

	extension(SizeIm)
	{

		public static SizeIm Parse(string resText)
		{
			string[] resFull = resText.Split(Strings.Constants.MUL_SIGN);

			int w = -1, h = -1;

			if (resFull.Length == 1 && resFull[0] == resText) {
				const string TIMES_DELIM = "&times;";

				if (resText.Contains(TIMES_DELIM)) {
					resFull = resText.Split(TIMES_DELIM);
				}
			}

			if (resFull.Length == 2) {
				w = Int32.Parse(resFull[0]);
				h = Int32.Parse(resFull[1]);
			}

			return new(w, h);
		}

		public static SizeIm Maximum => SizeImMax;

		public static SizeIm Minimum => SizeImMin;

	}

	extension(ImImage image)
	{
		[MDR]
		public ImImage ResizeByFactor(SizeIm newSize)
		{
			var cs = image.Size.ResizeByFactor(newSize);

			// Resize the image
			var resized = image.Clone(ctx => ctx.Resize(new ResizeOptions
			{
				Size = cs,
			}));
			return resized;
		}

	}

}