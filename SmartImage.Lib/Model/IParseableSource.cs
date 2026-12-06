// Author: Deci | Project: SmartImage.Lib | Name: IParseableSource.cs
// Date: 2026/05/24 @ 01:05:37

namespace SmartImage.Lib.Model;

public interface IParseableSource<in TSource, in TData, out TItem>
{

	static abstract TItem ParseSource(TSource source, TData data);

}