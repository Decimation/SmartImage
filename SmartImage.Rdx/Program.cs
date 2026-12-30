using System.Diagnostics;
using System.Reflection;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using SmartImage.Lib;
using SmartImage.Lib.Internal.Integration;
using SmartImage.Rdx.Commands.Common;
using SmartImage.Rdx.Commands.Integration;
using SmartImage.Rdx.Commands.Search;
using SmartImage.Rdx.Shell;
using SmartImage.Rdx.Utilities;
using SmartImage.Shared;
using Spectre.Console;
using Spectre.Console.Cli;

#pragma warning disable CS8601 // Possible null reference assignment.

namespace SmartImage.Rdx;

public static class Program
{

	public static readonly Assembly Assembly = Assembly.GetExecutingAssembly();

	public static readonly Version Version = Assembly.GetName().Version;

	public static readonly CancellationTokenSource Cts = new();

	public static async Task<int> Main(string[] args)
	{
		/*AppDomain.CurrentDomain.UnhandledException += (sender, eventArgs) =>
		{
			Trace.WriteLine($"{sender} -> {eventArgs}");
		};*/
		
		if (BaseOSIntegration.IsWindows) {
			Console.Title = R1.Name;
		}

		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

		var services = new ServiceCollection();
		services.AddSmartImage();
  
		var registrar = new TypeRegistrar(services);

#if DEBUG

		// Debugger.Launch();
		HandleArgs(ref args);
#endif


		DisplayHeader();

		var app = new CommandApp<SearchCommand>(registrar);

		app.Configure(static c =>
		{
#if DEBUG
			c.PropagateExceptions();
			c.ValidateExamples();
#endif
			var helpProvider = new CustomHelpProvider(c.Settings);
			c.SetHelpProvider(helpProvider);

			c.AddCommand<IntegrationCommand>("integrate")
				.WithDescription("Configure system integration such as context menu");
		});

		int x = ProjectConstants.EC_OK;

		try {
			x = await app.RunAsync(args, Cts.Token);

		}
		catch (Exception e) {
			AnsiConsole.Write($"Unhandled exception: {e.Message}");
			AnsiConsole.WriteException(e);
			x = ProjectConstants.EC_ERROR;
		}
		finally {

			if (x != ProjectConstants.EC_OK) {
				await AnsiConsole.ConfirmAsync("Press any key to continue");
			}
		}

		return x;
	}

	private static void DisplayHeader()
	{
		var ff = FigletFont.LoadFromResource(R2.ResourceManager, nameof(R2.Fg_larry3d), out var ms);

		var fg = new FigletText(ff, R1.Name)
			.Centered()
			.Color(ElementStyles.Clr_Misc1);

		AnsiConsole.Write(fg);

		ms.Dispose();
	}

	private static void HandleArgs(ref string[] args)
	{
		if (args.Length == 0) {

			// todo

			/*if (Clipboard.Open()) {
				/*var hasBmp = Clipboard.IsFormatAvailable((uint) ClipboardFormat.CF_BITMAP);

				if (hasBmp) {
					var data = (nint) Clipboard.GetData((uint) ClipboardFormat.CF_BITMAP);
					var sz   = Native.GlobalSize(data);
					var buf  = new byte[sz];
					Marshal.Copy(data, buf, 0, (int) sz);
					var mg = await Image.LoadAsync(new MemoryStream(buf));

				}#1#

				var hasFileName = Clipboard.IsFormatAvailable((uint) ClipboardFormat.FileNameW);

			}*/

			// var s = AnsiConsole.Ask<string>("...");

		}

		/*if (args.Length == 0) {
			var prompt = new TextPrompt<string>("Input")
			{
				Converter = s =>
				{
					/*
					var task = SearchQuery.FromSourceAsync(s);
					task.Wait();
					var res = task.Result;
					#1#

					if (AllocImage.IsValidSourceType(s)) {
						// var sq = SearchQuery.FromSourceAsync(s).Result;

						return s;
					}

					else {
						return null;
					}
				}
			};
			var sz = AnsiConsole.Prompt(prompt);

			args = [sz];
		}*/

#if !DEBUG
		

		if (Console.IsInputRedirected) {
			Trace.WriteLine("Input redirected");

			var pipeInput = ConsoleUtil.ParseInputStream();

			var newArgs = new string[args.Length + 1];
			newArgs[0] = pipeInput;
			args.CopyTo(newArgs, 1);

			args = newArgs;

			AnsiConsole.WriteLine($"Received input from stdin");
		}
#endif

	}
}