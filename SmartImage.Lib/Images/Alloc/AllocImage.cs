// Author: Deci | Project: SmartImage.Lib | Name: AllocImage.cs
// Date: 2026/12/22 @ 15:12:33

namespace SmartImage.Lib.Images.Alloc;

public union AllocImage(AllocImageStream, AllocImageUrl, AllocImageFile)
{

	internal const AllocOptions Default = AllocOptions.Default | AllocOptions.AutoAllocImage | AllocOptions.AcquireAllocations;

	public static bool IsValidSourceType([CBN] object o)
	{
		if (o == null) {
			return false;
		}

		bool isFile   = AllocImageFile.IsValidType(o, out var f);
		bool isUri    = AllocImageUrl.IsValidType(o, out var url);
		bool isStream = AllocImageStream.IsValidType(o, out Stream stream);

		bool ok = isFile || isUri || isStream;

		return ok;
	}

}