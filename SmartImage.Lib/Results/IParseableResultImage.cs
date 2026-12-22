// Author: Deci | Project: SmartImage.Lib | Name: IParseableResultImage.cs
// Date: 2026/12/12 @ 16:12:31

using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Results;

public interface IParseableResultImage<out TResult> : IParseable<TResult, IResultItem, IAllocImage> /*where TItem : IScannableItem*/ { }