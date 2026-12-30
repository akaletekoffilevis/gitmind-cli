using System.CommandLine;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class HistoryCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("history", "Show commit history");
        var limitOption = new Option<int>("-n", "--limit")
        {
            Description = "Number of commits to show",
            DefaultValueFactory = _ => 10
        };
        command.Add(limitOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null)
            {
                AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]");
                return 1;
            }

            var runner = new GitMind.Infrastructure.Git.GitProcessRunner();
            var limit = parseResult.GetValue(limitOption);
            var (exitCode, stdout, _) = await runner.RunAsync(
                $"log --oneline -n {limit} --decorate", info.RootPath, cancellationToken);

            if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
            {
                AnsiConsole.MarkupLine("[yellow]No commits found.[/]");
                return 0;
            }

            var table = new Table().Border(TableBorder.Rounded);
            table.AddColumn("[blue]Hash[/]");
            table.AddColumn("[blue]Message[/]");
            foreach (var line in stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split(' ', 2);
                var hash = parts.Length > 0 ? parts[0] : "";
                var msg = parts.Length > 1 ? parts[1] : "";
                table.AddRow($"[yellow]{hash}[/]", msg);
            }
            AnsiConsole.Write(table);
            return 0;
        });

        return command;
    }
}