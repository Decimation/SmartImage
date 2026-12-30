// Author: Deci | Project: SmartImage.Lib | Name: ISourceTypeValidator.cs
// Date: 2026/12/30 @ 00:12:57

namespace SmartImage.Lib.Images.Alloc;

public interface ISourceTypeValidator<TQuery>
{

	static abstract bool IsValidType(object o, out TQuery query);

}