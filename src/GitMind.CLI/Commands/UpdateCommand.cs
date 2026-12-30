using System.CommandLine;
using GitMind.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class UpdateCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("update", "Check for updates");
        var checkOption = new Option<bool>("--check")
        {
            Description = "Only check, don't install"
        };
        command.Add(checkOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var updateService = new UpdateService(new System.Net.Http.HttpClient());
            var currentVersion = "1.0.0";
            var result = await updateService.CheckForUpdatesAsync(currentVersion, cancellationToken);

            if (!result.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[yellow]{result.Error}[/]");
                return 0;
            }

            var (latest, url, isNewer) = result.Value;
            if (isNewer)
            {
                AnsiConsole.MarkupLine($"[green]New version available: {latest}[/]");
                AnsiConsole.MarkupLine($"[dim]Current: {currentVersion}[/]");
                AnsiConsole.MarkupLine($"[dim]Download: {url}[/]");
                AnsiConsole.MarkupLine("[yellow]Update with: dotnet tool update --global GitMind.CLI[/]");
            }
            else
            {
                AnsiConsole.MarkupLine($"[green]GitMind CLI v{currentVersion} is up to date.[/]");
            }
            return 0;
        });

        return command;
    }
}