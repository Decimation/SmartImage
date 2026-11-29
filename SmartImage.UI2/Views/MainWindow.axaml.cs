using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using ReactiveUI;
using ReactiveUI.Avalonia;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using SmartImage.UI2.ViewModels;

namespace SmartImage.UI2.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{

	public MainWindow()
	{
		InitializeComponent();

		this.WhenActivated(disposables =>
		{
			// Double-clicking a result opens it
			Signal.FromEventPattern<TappedEventArgs>(h => Lb_Items.DoubleTapped += h,
			                                         h => Lb_Items.DoubleTapped -= h)
			      .Select(static _ => RxVoid.Default)
			      .InvokeCommand(ViewModel!.OpenItemCommand)
			      .DisposeWith(disposables);
		});
	}

	private async void CopyLink_Click(object? sender, RoutedEventArgs e)
	{
		if (sender is MenuItem { Tag: string link } && Clipboard is { } clipboard) {
			await clipboard.SetTextAsync(link);
		}
	}

}
