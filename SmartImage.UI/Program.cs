// ReSharper disable RedundantUsingDirective.Global

#region Global usings

global using MN = System.Diagnostics.CodeAnalysis.MaybeNullAttribute;
global using NNW = System.Diagnostics.CodeAnalysis.NotNullWhenAttribute;
global using NN = System.Diagnostics.CodeAnalysis.NotNullAttribute;
global using NN2 = JetBrains.Annotations.NotNullAttribute;
global using MNNW = System.Diagnostics.CodeAnalysis.MemberNotNullWhenAttribute;
global using MNN = System.Diagnostics.CodeAnalysis.MemberNotNullAttribute;
global using CMN = System.Runtime.CompilerServices.CallerMemberNameAttribute;
global using JPN = System.Text.Json.Serialization.JsonPropertyNameAttribute;
global using JI = System.Text.Json.Serialization.JsonIgnoreAttribute;
global using ICBN = JetBrains.Annotations.ItemCanBeNullAttribute;
global using Url = Flurl.Url;
global using USI = JetBrains.Annotations.UsedImplicitlyAttribute;
global using CAE = System.Runtime.CompilerServices.CallerArgumentExpressionAttribute;
global using ISImage = SixLabors.ImageSharp.Image;
global using CBN = JetBrains.Annotations.CanBeNullAttribute;
global using INN = JetBrains.Annotations.ItemNotNullAttribute;
global using MURV = JetBrains.Annotations.MustUseReturnValueAttribute;
global using CA = JetBrains.Annotations.ContractAnnotationAttribute;

#endregion

using System;
using System.Runtime.InteropServices;
using Avalonia;
using ReactiveUI.Avalonia;

namespace SmartImage.UI;

public class Program
{

	// Initialization code. Don't use any Avalonia, third-party APIs or any
	// SynchronizationContext-reliant code before AppMain is called: things aren't initialized
	// yet and stuff might break.
	[STAThread]
	public static int Main(string[] args)
	{
		var result = LaunchOptions.Parse(args);

		// Parse errors, --help, --version
		if (result.Errors.Count > 0 || result.Action is not null) {
			AttachParentConsole();
			return result.Invoke();
		}

		return Configure(new LaunchOptions(result))
			.StartWithClassicDesktopLifetime(args);
	}

	/// <summary>
	/// The application is a GUI executable, so on Windows it has no console output unless it attaches to its parent's console
	/// </summary>
	private static void AttachParentConsole()
	{
		if (OperatingSystem.IsWindows()) {
			AttachConsole(ATTACH_PARENT_PROCESS);
		}
	}

	private const uint ATTACH_PARENT_PROCESS = UInt32.MaxValue;

	[DllImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool AttachConsole(uint processId);

	// Avalonia configuration, don't remove; also used by visual designer (which requires it to be parameterless).
	public static AppBuilder BuildAvaloniaApp()
		=> Configure(new LaunchOptions());

	private static AppBuilder Configure(LaunchOptions options)
		=> AppBuilder.Configure(() => new App { Options = options })
		             .UsePlatformDetect()
		             .WithInterFont()
		             .LogToTrace()
		             .UseReactiveUI(builder =>
		             {
			             // NOTE: UseReactiveUI builds the ReactiveUI app itself; don't call BuildApp() here
			             builder.WithRegistration(locator =>
			             {
				             // locator.RegisterLazySingleton(() => new MainWindowViewModel());
			             });
		             })
		             .RegisterReactiveUIViewsFromAssemblyOf<App>();

}