// Author: Deci | Project: SmartImage.Lib | Name: IFromSource.cs
// Date: 2026/02/28 @ 01:02:42

using SmartImage.Lib.Engines.Results;

namespace SmartImage.Lib.Images.Alloc;

public interface IFromSource<TResult, in TSource> /*where TItem : IAllocImage*/
{

	static abstract Task<TResult> FromSourceAsync(TSource src, bool autoInit = true, bool autoDisposeOnError = true, CancellationToken ct = default);

}

public interface IFromSource<TResult> : IFromSource<TResult, object> { }

// public interface IFromSourceItem<TResult, in TSource> : IFromSource<TResult, TSource> where TResult : IAllocSource /*where TResultItem : IResultItem*/ { }

// public interface IFromSourceItem<TResult> : IFromSourceItem<TResult, IResultItem> where TResult : IAllocSource /*where TResultItem : IResultItem*/ { }