using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class PrCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("pr", "Manage Pull Requests");

        // pr analyze
        var analyzeCmd = new Command("analyze", "Analyze changes for PR");
        analyzeCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null)
            {
                AnsiConsole.MarkupLine("[red]Not a Git repository.[/]");
                return 1;
            }

            var runner = new GitMind.Infrastructure.Git.GitProcessRunner();
            var (exitCode, stdout, _) = await runner.RunAsync("log --oneline main..HEAD", info.RootPath, cancellationToken);
            if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
            {
                AnsiConsole.MarkupLine("[yellow]No commits ahead of main.[/]");
                return 0;
            }

            AnsiConsole.MarkupLine("[bold]Commits in this PR:[/]");
            foreach (var line in stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                AnsiConsole.MarkupLine($"  [yellow]{line}[/]");
            }
            return 0;
        });
        command.Add(analyzeCmd);

        // pr generate
        var generateCmd = new Command("generate", "Generate PR title and description with AI");
        generateCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var diffService = services.GetRequiredService<IGitDiffService>();
            var aiService = services.GetRequiredService<IAIAnalysisService>();

            var diffResult = await diffService.GetDiffAsync(true, null, cancellationToken);
            if (!diffResult.IsSuccess || diffResult.Value.Files.Count == 0)
            {
                // Try unstaged
                diffResult = await diffService.GetDiffAsync(false, null, cancellationToken);
            }

            if (!diffResult.IsSuccess || diffResult.Value.Files.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No changes to generate PR for.[/]");
                return 1;
            }

            AnsiConsole.MarkupLine("[blue]Generating PR description with AI...[/]");
            var result = await aiService.AnalyzeChangesAsync(diffResult.Value.RawDiff, cancellationToken);
            if (!result.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]PR Description:[/]");
            AnsiConsole.WriteLine(result.Value);
            return 0;
        });
        command.Add(generateCmd);

        // pr create
        var createCmd = new Command("create", "Create a Pull Request on GitHub");
        var titleOption = new Option<string?>("-t", "--title")
        {
            Description = "PR title"
        };
        var bodyOption = new Option<string?>("-b", "--body")
        {
            Description = "PR body/description"
        };
        var baseOption = new Option<string>("--base")
        {
            Description = "Base branch",
            DefaultValueFactory = _ => "main"
        };
        var headOption = new Option<string?>("--head")
        {
            Description = "Head branch (default: current)"
        };
        createCmd.Add(titleOption);
        createCmd.Add(bodyOption);
        createCmd.Add(baseOption);
        createCmd.Add(headOption);
        createCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var prService = services.GetRequiredService<IGitHubPRService>();
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();

            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null)
            {
                AnsiConsole.MarkupLine("[red]Not a Git repository.[/]");
                return 1;
            }

            var title = parseResult.GetValue(titleOption);
            var body = parseResult.GetValue(bodyOption) ?? "";
            var baseBranch = parseResult.GetValue(baseOption)!;
            var head = parseResult.GetValue(headOption) ?? info.Branch;

            if (string.IsNullOrWhiteSpace(title))
            {
                title = AnsiConsole.Ask<string>("PR title:");
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                // Generate with AI
                var diffService = services.GetRequiredService<IGitDiffService>();
                var aiService = services.GetRequiredService<IAIAnalysisService>();
                var diffResult = await diffService.GetDiffAsync(true, null, cancellationToken);
                if (diffResult.IsSuccess && diffResult.Value.Files.Count > 0)
                {
                    var analysisResult = await aiService.AnalyzeChangesAsync(diffResult.Value.RawDiff, cancellationToken);
                    if (analysisResult.IsSuccess)
                        body = analysisResult.Value;
                }
            }

            AnsiConsole.MarkupLine($"[blue]Creating PR: {head} → {baseBranch}[/]");
            var result = await prService.CreatePullRequestAsync(title!, body, head, baseBranch, cancellationToken);

            if (!result.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }

            AnsiConsole.MarkupLine($"[green]{result.Value}[/]");
            return 0;
        });
        command.Add(createCmd);

        return command;
    }
}