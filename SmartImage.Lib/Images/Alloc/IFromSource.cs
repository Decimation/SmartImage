// Author: Deci | Project: SmartImage.Lib | Name: IFromSource.cs
// Date: 2026/02/28 @ 01:02:42

using SmartImage.Lib.Engines.Results;

namespace SmartImage.Lib.Images.Alloc;

public interface IFromSource<TItem> /*where TItem : IAllocImage*/
{

	static abstract Task<TItem> FromSourceAsync(object src, bool autoInit = true, bool autoDisposeOnError = true, CancellationToken ct = default);
}

public interface IFromSourceItem<TItem, in TResult> /*where TItem:IAllocImage*/ /*where TResultItem : IResultItem*/ { }