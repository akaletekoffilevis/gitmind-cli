using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class AutoCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("auto", "Run automated Git workflow");
        var dryRunOption = new Option<bool>("--dry-run")
        {
            Description = "Show what would be done without executing"
        };
        var yesOption = new Option<bool>("-y", "--yes")
        {
            Description = "Skip confirmation prompts"
        };
        command.Add(dryRunOption);
        command.Add(yesOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var dryRun = parseResult.GetValue(dryRunOption);
            var yes = parseResult.GetValue(yesOption);
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var diffService = services.GetRequiredService<IGitDiffService>();
            var aiService = services.GetRequiredService<IAIAnalysisService>();
            var commitService = services.GetRequiredService<IGitCommitWorkflowService>();

            AnsiConsole.Write(new Rule("[blue]GitMind Auto Workflow[/]").RuleStyle("blue"));
            AnsiConsole.WriteLine();

            // Step 1: Detect repository
            await AnsiConsole.Status()
                .StartAsync("[blue]Detecting repository...[/]", async ctx =>
                {
                    ctx.Spinner(Spinner.Known.Dots);
                    await Task.Delay(100); // small delay for visual feedback
                });

            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null)
            {
                AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]");
                return 1;
            }
            AnsiConsole.MarkupLine($"[green]✓ Repository:[/] {info.RootPath}");
            AnsiConsole.MarkupLine($"[green]✓ Branch:[/] {info.Branch}");
            AnsiConsole.WriteLine();

            // Step 2: Analyze changes
            var diffResult = await diffService.GetDiffAsync(false, null, cancellationToken);
            if (!diffResult.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]✗ {diffResult.Error}[/]");
                return 1;
            }

            var diff = diffResult.Value;
            if (diff.Files.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No changes to commit.[/]");
                return 0;
            }

            AnsiConsole.MarkupLine($"[green]✓ {diff.Files.Count} file(s) changed[/] [dim](+{diff.Insertions} -{diff.Deletions})[/]");
            foreach (var f in diff.Files)
                AnsiConsole.MarkupLine($"  [dim]{f.ChangeType}: {f.Path}[/]");
            AnsiConsole.WriteLine();

            // Step 3: Security scan
            AnsiConsole.MarkupLine("[blue]🔒 Security scan...[/]");
            var sensitiveFiles = diff.Files.Where(f =>
                f.Path.Contains(".env") ||
                f.Path.EndsWith(".pem") ||
                f.Path.EndsWith(".key") ||
                f.Path.Contains("secret") ||
                f.Path.Contains("password")).ToList();

            if (sensitiveFiles.Count > 0)
            {
                AnsiConsole.MarkupLine("[red]⚠ WARNING: Sensitive files detected![/]");
                foreach (var f in sensitiveFiles)
                    AnsiConsole.MarkupLine($"  [red]{f.Path}[/]");
                if (!dryRun && !yes)
                {
                    bool cont;
                    try { cont = AnsiConsole.Confirm("Continue anyway?"); }
                    catch (NotSupportedException) { cont = true; }
                    if (!cont)
                    {
                        AnsiConsole.MarkupLine("[yellow]Aborted.[/]");
                        return 1;
                    }
                }
            }
            else
            {
                AnsiConsole.MarkupLine("[green]✓ No sensitive files detected.[/]");
            }
            AnsiConsole.WriteLine();

            // Step 4: Generate commit message with AI
            string message = "";
            await AnsiConsole.Status()
                .StartAsync("[blue]Generating commit message with AI...[/]", async ctx =>
                {
                    ctx.Spinner(Spinner.Known.Dots);
                    var genResult = await aiService.GenerateCommitMessageAsync(diff.RawDiff, "", cancellationToken);
                    if (!genResult.IsSuccess)
                    {
                        AnsiConsole.MarkupLine($"[red]✗ {genResult.Error}[/]");
                        throw new Exception(genResult.Error);
                    }
                    message = genResult.Value;
                });

            AnsiConsole.MarkupLine($"[green]✓ Suggested commit:[/]");
            AnsiConsole.Write(new Panel(message)
                .Header("[blue]Commit Message[/]")
                .Border(BoxBorder.Rounded));
            AnsiConsole.WriteLine();

            // Step 5: Stage and commit
            if (dryRun)
            {
                AnsiConsole.MarkupLine("[yellow]Dry run - no changes will be made.[/]");
                return 0;
            }

            if (!yes)
            {
                bool proceed;
                try { proceed = AnsiConsole.Confirm("Proceed with commit?"); }
                catch (NotSupportedException) { proceed = true; }
                if (!proceed)
                {
                    AnsiConsole.MarkupLine("[yellow]Aborted.[/]");
                    return 0;
                }
            }

            AnsiConsole.MarkupLine("[blue]Staging and committing...[/]");
            var staging = factory.CreateStagingService(info.RootPath);
            await staging.StageFilesAsync(diff.Files.Select(f => f.Path), cancellationToken);

            var commitResult = await commitService.CommitAsync(message, cancellationToken);
            if (!commitResult.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]✗ {commitResult.Error}[/]");
                return 1;
            }

            var commit = commitResult.Value;
            AnsiConsole.MarkupLine($"[green]✓ Commit created:[/] {commit.Hash[..Math.Min(7, commit.Hash.Length)]}");
            AnsiConsole.WriteLine();

            // Step 6: Push
            AnsiConsole.MarkupLine("[blue]Push to remote?[/]");
            bool shouldPush = false;
            if (yes)
            {
                shouldPush = false;
                AnsiConsole.MarkupLine("[dim]Skipping push (use 'gitmind sync push' manually).[/]");
            }
            else
            {
                try { shouldPush = AnsiConsole.Confirm("Push to remote?", false); }
                catch (NotSupportedException) { shouldPush = false; }
            }

            if (shouldPush)
            {
                var (exitCode, _, stderr) = await new GitMind.Infrastructure.Git.GitProcessRunner().RunAsync(
                    $"push origin {info.Branch}", info.RootPath, cancellationToken);
                if (exitCode == 0)
                    AnsiConsole.MarkupLine("[green]✓ Pushed successfully.[/]");
                else
                    AnsiConsole.MarkupLine($"[red]✗ Push failed: {stderr}[/]");
            }

            AnsiConsole.WriteLine();
            AnsiConsole.Write(new Rule("[green]Workflow complete![/]").RuleStyle("green"));
            return 0;
        });

        return command;
    }
}