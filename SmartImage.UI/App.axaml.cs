using AsyncImageLoader;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SmartImage.UI2.Utilities;
using SmartImage.UI2.ViewModels;
using SmartImage.UI2.Views;

namespace SmartImage.UI2;

public class App : Application
{
	public override void Initialize()
	{
		ImageLoader.AsyncImageLoader = AllocImageLoader.Loader;

		AvaloniaXamlLoader.Load(this);
	}

	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
		{
			desktop.MainWindow = new MainWindow
			{
				DataContext = new MainWindowViewModel()
			};
		}

		base.OnFrameworkInitializationCompleted();
		
	}
}