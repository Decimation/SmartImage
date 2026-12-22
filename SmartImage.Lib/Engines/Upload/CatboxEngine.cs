using SmartImage.Lib.Engines.Upload.Base;

#pragma warning disable CS0618 // Type or member is obsolete
namespace SmartImage.Lib.Engines.Upload;

public sealed class CatboxEngine : BaseCatboxEngine
{

	public CatboxEngine() : base("https://catbox.moe/user/api.php")
	{
		MaxLength = 200_000_000L;
	}

}