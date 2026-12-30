using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Shared.Results;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class AnalyzeCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("analyze", "Analyze repository changes with AI");
        var stagedOption = new Option<bool>("--staged")
        {
            Description = "Analyze staged changes"
        };
        command.Add(stagedOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var diffService = services.GetRequiredService<IGitDiffService>();
            var aiService = services.GetRequiredService<IAIAnalysisService>();

            var staged = parseResult.GetValue(stagedOption);
            var diffResult = await diffService.GetDiffAsync(staged, null, cancellationToken);

            if (!diffResult.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]{diffResult.Error}[/]");
                return 1;
            }

            var diff = diffResult.Value;
            if (diff.Files.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]No changes to analyze.[/]");
                return 0;
            }

            AnsiConsole.MarkupLine($"[blue]Analyzing {diff.Files.Count} file(s)...[/]");

            var analysisResult = await aiService.AnalyzeChangesAsync(diff.RawDiff, cancellationToken);
            if (!analysisResult.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]{analysisResult.Error}[/]");
                return 1;
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]AI Analysis:[/]");
            AnsiConsole.WriteLine(analysisResult.Value);
            return 0;
        });

        return command;
    }
}