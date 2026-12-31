// Author: Deci | Project: SmartImage.Lib | Name: AllocImageFile.cs
// Date: 2024/07/17 @ 02:07:16

using SmartImage.Lib.Images.Scan;
using SmartImage.Lib.Model;

namespace SmartImage.Lib.Images.Alloc;

public class AllocImageFile : AllocImage, ISourceTypeValidator<FileInfo>
{

	internal AllocImageFile(FileInfo fi) : base(fi.FullName, AllocImageType.File)
	{
		LocalFileInfo = fi;
		LocalFilePath = Value;
	}

	public FileInfo LocalFileInfo { get; }

	public override string Name => LocalFileInfo.Name;

	public override async Task<bool> AllocSourceAsync(CancellationToken ct = default)
	{
		if (HasSource) {
			goto ret;
		}

		Source = await File.ReadAllBytesAsync(Value, ct);

		CalculateCryptoHash();

	ret:
		return HasSource;
	}

	public override string WriteImageToFile(string fn = null)
	{
		if (!HasLocalFilePath) {
			throw new FileNotFoundException(Value);
		}

		return Value;
	}

	public static bool IsValidType(object o, out FileInfo f)
	{
		f = null;

		if (o is string { } s && File.Exists(s)) {
			f = new FileInfo(s);
		}

		return f != null && ImageUtilities.FormatExtensions.Contains(f.Extension[1..]);
	}

}