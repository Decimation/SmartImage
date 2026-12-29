// ReSharper disable RedundantUsingDirective.Global

#region Aliases

global using SizeIm = SixLabors.ImageSharp.Size;

#endregion

using SixLabors.ImageSharp.Processing;
using Kantan.Text;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;

namespace SmartImage.Lib.Images;

public static class ImageUtilities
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

#region Image formats

	public static readonly IImageFormat[] ImageFormats = [PngFormat.Instance, JpegFormat.Instance, BmpFormat.Instance, GifFormat.Instance, WebpFormat.Instance];

	public static readonly string[] FormatExtensions = [.. ImageFormats.SelectMany(static fmt => fmt.FileExtensions)];

	public static readonly string[] ImageUrlSegmentBlacklist = ["thumbs", ".svg", ".ico", "twitter.svg", "pinterest.svg", "favicon", "logo"];

#endregion

}