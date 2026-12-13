using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using ReactiveUI.Avalonia;
using SmartImage.UI2.ViewModels;

namespace SmartImage.UI2.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{

	public MainWindow()
	{
		InitializeComponent();
	}

	/// <summary>
	/// Double-clicking a result opens its URL. Attached to the item template's root (inside the
	/// <see cref="TreeViewItem"/> header), so marking the event handled stops the header from
	/// also treating it as expand/collapse. <c>DoubleTapped</c> is bubble-only, so a tunnel
	/// handler on the tree would never fire. The expander chevron is outside the template and
	/// still toggles normally.
	/// </summary>
	private void ResultItem_DoubleTapped(object? sender, TappedEventArgs e)
	{
		e.Handled = true;

		if (ViewModel?.OpenItemCommand is ICommand cmd && cmd.CanExecute(null)) {
			cmd.Execute(null);
		}
	}

	private async void CopyLink_Click(object? sender, RoutedEventArgs e)
	{
		if (sender is MenuItem { Tag: string link } && Clipboard is { } clipboard) {
			await clipboard.SetTextAsync(link);
		}
	}

}
