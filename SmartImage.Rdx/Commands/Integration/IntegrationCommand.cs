// Author: Deci | Project: SmartImage.Rdx | Name: IntegrationCommand.cs
// Date: 2024/05/22 @ 16:05:51

using SmartImage.Lib;
using SmartImage.Lib.Utilities.Integration;
using SmartImage.Shared;
using Spectre.Console.Cli;

namespace SmartImage.Rdx.Commands.Integration;

internal class IntegrationCommand : Command<IntegrationCommandSettings>
{

	public override int Execute(CommandContext context, IntegrationCommandSettings settings, CancellationToken cancellationToken)
	{
		try {
			// AnsiConsole.WriteLine($"{AppSupport.IsContextMenuAdded}");

			if (settings.ContextMenu.HasValue) {
				var rv = BaseOSIntegration.Integration.HandleContextMenu(settings.ContextMenu.Value, settings.ContextMenuArguments);
				AC.WriteLine($"Context menu change: {rv}");
			}

			AC.WriteLine($"Context menu enabled: {BaseOSIntegration.Integration.IsContextMenuAdded}");
		}
		catch (Exception e) {
			AC.WriteException(e);
		}

		return ProjectConstants.EC_OK;
	}

}