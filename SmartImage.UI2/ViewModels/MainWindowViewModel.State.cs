// Author: Deci | Project: SmartImage.UI2 | Name: MainWindowViewModel.State.cs
// Date: 2026/11/28 @ 21:11:24

using Avalonia.Logging;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using SmartImage.UI2.Model;
using System;
using System.Collections.Specialized;

namespace SmartImage.UI2.ViewModels;

public partial class MainWindowViewModel
{

	private static IObservable<(string Operation, Exception Exception)> ThrownExceptions(IReactiveCommand command, string operation)
	{
		return command.ThrownExceptions.Select(e => (operation, e));
	}

	private void OnCommandError((string Operation, Exception Exception) error)
	{
		var (operation, e) = error;

		if (e is OperationCanceledException) {
			return;
		}

		Logger.Sink?.Log(LogEventLevel.Error, operation, this, $"{e}");
		ErrorMessage = $"{operation} failed: {e.Message}";
	}

	/// <returns>Signal that fires whenever <paramref name="node"/>'s children change</returns>
	private static IObservable<NotifyCollectionChangedEventArgs> ChildrenChanged(ResultNode node)
	{
		return Signal.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
			             h => node.Children.CollectionChanged += h,
			             h => node.Children.CollectionChanged -= h)
		             .Select(static e => e.EventArgs);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && !IsDisposed) {
			m_superCts.Cancel();
			m_superCts.Dispose();
			m_gdlCts.Cancel();
			m_gdlCts.Dispose();
			m_scanCts.Cancel();
			m_scanCts.Dispose();
			Query?.Dispose();
			m_client.Dispose();
		}

		m_inputBlacklist.Clear();

		base.Dispose(disposing);
	}

}