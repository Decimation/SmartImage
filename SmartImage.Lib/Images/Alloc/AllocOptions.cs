// Author: Deci | Project: SmartImage.Lib | Name: AllocOptions.cs
// Date: 2026/12/22 @ 15:12:03

namespace SmartImage.Lib.Images.Alloc;

#pragma warning disable CS0168

/// <summary>
/// <see cref="IAllocFromSource{TResult,TSource}"/>
/// </summary>
[Flags]
public enum AllocOptions
{

	None = 0,

	AutoInit = 1 << 0,

	AutoDisposeOnError = 1 << 1,

	/// <summary>
	/// <see cref="IAllocImage.AllocSourceAsync"/>
	/// </summary>
	/// <remarks><see cref="AutoAllocSource"/> → <see cref="AutoInit"/></remarks>
	AutoAllocSource = 1 << 2,

	/// <summary>
	/// <see cref="IAllocImage.AllocImageAsync"/>
	/// </summary>
	/// <remarks><see cref="AutoAllocImage"/> → (<see cref="AutoInit"/> ∧ <see cref="AutoAllocSource"/>)</remarks>
	AutoAllocImage = 1 << 3,

	/// <summary>
	/// If source is an allocated object, then ownership will be transferred to <see cref="IAllocFromSource{TResult,TSource}.FromSourceAsync"/> from the caller
	/// (i.e., RAII)
	/// </summary>
	AcquireAllocations = 1 << 4,

	Default = AutoInit | AutoAllocSource | AutoDisposeOnError

}