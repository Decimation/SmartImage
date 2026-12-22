// Read S SmartImage.Lib BaseUploadResponse.cs
// 2023-05-28 @ 7:49 PM

using SmartImage.Lib.Images.Model;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Engines.Upload;

public interface IUploadResult : IUrl, ILength { }

public class UploadResult : IUploadResult
{

	public Url Url { get; internal set; }

	[JPN("Size")]
	public long? Length { get; internal set; }

	public UploadResult() { }

	public UploadResult(Url url, long? size)
	{
		Url    = url;
		Length = size;
	}

	public override string ToString()
	{
		return Url;
	}

}