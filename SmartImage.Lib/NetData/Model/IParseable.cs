// Author: Deci | Project: SmartImage.Lib | Name: IParseable.cs
// Date: 2026/05/24 @ 01:05:37

namespace SmartImage.Lib.NetData.Model;

/// <typeparam name="TResult">Resultant parsed type</typeparam>
/// <typeparam name="TSource">Source type</typeparam>
/// <typeparam name="TData">Auxiliary type</typeparam>
public interface IParseable<out TResult, in TSource, in TData>
{

	static abstract TResult Parse(TSource source, TData data);

}