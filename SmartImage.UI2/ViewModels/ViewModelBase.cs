// Author: Deci | Project: SmartImage.UI2 | Name: ViewModelBase.cs
// Date: 2025/08/06 @ 11:08:49

using System;
using ReactiveUI;
using ReactiveUI.Primitives.Disposables;

namespace SmartImage.UI2.ViewModels;

/// <summary>
/// Base for all view models.
/// </summary>
/// <remarks>
/// Subscriptions made by a view model should be added to <see cref="Disposables"/> (via <c>DisposeWith</c>)
/// so they are released together when the view model is disposed.
/// </remarks>
public abstract class ViewModelBase : ReactiveObject, IDisposable
{

	protected MultipleDisposable Disposables { get; } = new();

	public bool IsDisposed { get; private set; }

	protected virtual void Dispose(bool disposing)
	{
		if (IsDisposed) {
			return;
		}

		IsDisposed = true;

		if (disposing) {
			Disposables.Dispose();
		}
	}

	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}

}
