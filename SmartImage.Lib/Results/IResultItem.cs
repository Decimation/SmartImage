// Author: Deci | Project: SmartImage.Lib | Name: IResultItem.cs
// Date: 2026/02/08 @ 01:02:26

using System.ComponentModel;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Results;

public interface IResultItem : IResultMetadata, IDisposable, ISimilarity, IPerceptualHash, IUrl, INotifyPropertyChanged
{

	SearchResult Root { get; }

	bool IsRaw { get; }
}