using AsyncImageLoader;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using SmartImage.Lib;
using SmartImage.Lib.Internal.Integration;
using SmartImage.Lib.NetData.Cookies;
using SmartImage.UI.Utilities;
using SmartImage.UI.ViewModels;
using SmartImage.UI.Views;

namespace SmartImage.UI;

public class App : Application
{

	public override void Initialize()
	{
		ImageLoader.AsyncImageLoader = AllocImageLoader.Loader;
		AvaloniaXamlLoader.Load(this);
	}

	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
			var services = new ServiceCollection()
			               .AddSmartImage()
			               .AddSingleton<MainWindowViewModel>()
			               .BuildServiceProvider();

			AllocImageLoader.s_httpHandler.Cookies = services.GetRequiredService<CookiesSource>();

			desktop.MainWindow = new MainWindow
			{
				DataContext = services.GetRequiredService<MainWindowViewModel>()
			};
		}

		base.OnFrameworkInitializationCompleted();

	}

}