// Author: Deci | Project: SmartImage.UI2 | Name: MainWindowViewModel.State.cs
// Date: 2026/11/28 @ 21:11:24

using System;
using Avalonia.Logging;
using ReactiveUI;
using ReactiveUI.Primitives;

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