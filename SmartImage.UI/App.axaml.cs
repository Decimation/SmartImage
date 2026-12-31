using System.Windows.Input;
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

	public LaunchOptions Options { get; init; } = new();

	public override void Initialize()
	{
		ImageLoader.AsyncImageLoader = AllocImageLoader.Loader;
		AvaloniaXamlLoader.Load(this);
	}

	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
			// Overrides must be applied before the view model reads the config
			var config = new SearchConfig();
			Options.ApplyTo(config);

			var services = new ServiceCollection()
			               .AddSmartImage()
			               .AddSingleton(config)
			               .AddSingleton(Options)
			               .AddSingleton<MainWindowViewModel>()
			               .BuildServiceProvider();

			AllocImageLoader.s_httpHandler.Cookies = services.GetRequiredService<CookiesSource>();

			var viewModel = services.GetRequiredService<MainWindowViewModel>();

			desktop.MainWindow = new MainWindow
			{
				DataContext = viewModel
			};

			if (Options.Query is not null) {
				desktop.MainWindow.Opened += (_, _) =>
				{
					// Not executable if the query is invalid
					if (viewModel.UploadCommand is ICommand cmd && cmd.CanExecute(null)) {
						cmd.Execute(null);
					}
				};
			}
		}

		base.OnFrameworkInitializationCompleted();

	}

}