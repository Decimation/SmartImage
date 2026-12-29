// Author: Deci | Project: SmartImage.Lib | Name: IAllocImageView.cs
// Date: 2026/07/18 @ 18:07:02

using SmartImage.Lib.Results;

namespace SmartImage.Lib.Images.Alloc;

/// <summary>
/// Describes a type that contains a <em>view</em> of a type <typeparamref name="TAllocImage"/> of <see cref="IAllocImage"/>
/// </summary>
/// <remarks>Only <see cref="ScannedResultItem"/> for now</remarks>
public interface IAllocImageView<out TAllocImage> where TAllocImage : IAllocImage
{

	TAllocImage AllocImage { get; }

}