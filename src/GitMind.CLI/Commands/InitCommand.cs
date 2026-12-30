using System.CommandLine;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;
using System.Text.Json;

namespace GitMind.CLI.Commands;

public static class InitCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("init", "Initialize GitMind configuration for the current repository");

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);

            if (info is null)
            {
                AnsiConsole.MarkupLine("[yellow]Not a Git repository. Config will be created in current directory.[/]");
            }

            var configFile = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");

            var config = new
            {
                ai = new { provider = "gemini", language = "fr", api_key = "" },
                commit = new { convention = "conventional", max_length = 100 },
                workflow = new { mode = "hybrid", auto_push = false, confirm_commit = true, confirm_push = true },
                security = new { detect_secrets = true, protect_force_push = true }
            };

            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(configFile, json, cancellationToken);

            AnsiConsole.Write(new Panel("[green]GitMind initialized successfully![/]\n[dim]Config written to .gitmind[/]")
                .Header("[blue]Init[/]")
                .Border(BoxBorder.Rounded));
            return 0;
        });

        return command;
    }
}