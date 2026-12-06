using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using ReactiveUI;
using ReactiveUI.Avalonia;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using Avalonia.VisualTree;
using SmartImage.UI2.ViewModels;

namespace SmartImage.UI2.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{

	public MainWindow()
	{
		InitializeComponent();

		// Double-clicking a result opens it. Handled on the tunnel route so TreeViewItem
		// doesn't treat the double-click as expand/collapse (the chevron still toggles).
		// Lb_Items lives as long as the window, so the handler needn't be removed.
		Lb_Items.AddHandler(DoubleTappedEvent, OnItemDoubleTapped, RoutingStrategies.Tunnel);
	}

	private void OnItemDoubleTapped(object? sender, TappedEventArgs e)
	{
		// Leave double-clicks on the expander chevron alone
		if (e.Source is Visual source && source.FindAncestorOfType<ToggleButton>(includeSelf: true) is not null) {
			return;
		}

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
