// Author: Deci | Project: SmartImage.Lib | Name: IAllocFromSource.cs
// Date: 2026/02/28 @ 01:02:42

namespace SmartImage.Lib.Images.Alloc;

public interface IAllocFromSource<TResult, in TSource> /*where TItem : IAllocImage*/
{

	static abstract Task<TResult> FromSourceAsync(TSource src, AllocOptions opt = AllocOptions.Default, CancellationToken ct = default);

}

public interface IAllocFromSource<TResult> : IAllocFromSource<TResult, object> { }

public interface ISourceValidator<TQuery>
{

	static abstract bool IsValidType(object o, out TQuery query);

}

// public interface IFromSourceItem<TResult, in TSource> : IAllocFromSource<TResult, TSource> where TResult : IAllocSource /*where TResultItem : IResultItem*/ { }

// public interface IFromSourceItem<TResult> : IFromSourceItem<TResult, IResultItem> where TResult : IAllocSource /*where TResultItem : IResultItem*/ { }