// Author: Deci | Project: SmartImage.Lib | Name: IParseable.cs
// Date: 2026/05/24 @ 01:05:37

namespace SmartImage.Lib.Model;

public interface IParseable<out TResult, in TSource, in TData>
{

	static abstract TResult Parse(TSource source, TData data);

}