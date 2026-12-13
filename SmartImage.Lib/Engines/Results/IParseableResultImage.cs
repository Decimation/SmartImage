// Author: Deci | Project: SmartImage.Lib | Name: IParseableResultImage.cs
// Date: 2026/12/12 @ 16:12:31

using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Model;

namespace SmartImage.Lib.Engines.Results;

public interface IParseableResultImage<out TResult> : IParseable<TResult, IResultItem, IAllocImage> /*where TItem : IScannableItem*/ { }