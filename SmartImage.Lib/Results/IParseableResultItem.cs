// Author: Deci | Project: SmartImage.Lib | Name: IParseableResultItem.cs
// Date: 2025/04/16 @ 01:04:44

using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Results;

public interface IParseableResultItem<out TResult, in TSource> : IParseable<TResult, TSource, SearchResult> 
	where TResult : IResultItem { }