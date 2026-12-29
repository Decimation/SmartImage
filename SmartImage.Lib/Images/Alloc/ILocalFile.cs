// Author: Deci | Project: SmartImage.Lib | Name: ILocalFile.cs
// Date: 2026/12/29 @ 15:12:20

namespace SmartImage.Lib.Images.Alloc;

public interface ILocalFile
{

	string LocalFilePath { get; }

	bool HasLocalFilePath { get; }

}