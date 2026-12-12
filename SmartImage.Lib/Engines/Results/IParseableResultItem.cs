// Author: Deci | Project: SmartImage.Lib | Name: IParseableResultItem.cs
// Date: 2025/04/16 @ 01:04:44

using SmartImage.Lib.Model;

namespace SmartImage.Lib.Engines.Results;

public interface IParseableResultItem<out TResult, in TSource> : IParseable<TResult, TSource, SearchResult> 
	where TResult : IResultItem { }