using System.CommandLine;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class UndoCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("undo", "Undo Git operations");

        // undo staging
        var stagingCmd = new Command("staging", "Unstage all staged files");
        stagingCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var staging = factory.CreateStagingService(info.RootPath);
            try
            {
                await staging.UnstageAllAsync(cancellationToken);
                AnsiConsole.MarkupLine("[green]✓ All files unstaged.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.Write(new Panel($"[red]{ex.Message}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            return 0;
        });
        command.Add(stagingCmd);

        // undo commit (soft reset)
        var commitCmd = new Command("commit", "Undo last commit (keep changes)");
        commitCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            AnsiConsole.MarkupLine("[yellow]⚠ This will undo the last commit but keep your changes.[/]");
            if (!AnsiConsole.Confirm("Proceed?"))
            {
                AnsiConsole.MarkupLine("[yellow]Aborted.[/]");
                return 0;
            }

            var runner = new GitMind.Infrastructure.Git.GitProcessRunner();
            var (exitCode, _, stderr) = await runner.RunAsync("reset --soft HEAD~1", info.RootPath, cancellationToken);
            if (exitCode == 0)
                AnsiConsole.MarkupLine("[green]✓ Last commit undone. Changes are staged.[/]");
            else
                AnsiConsole.Write(new Panel($"[red]{stderr}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
            return exitCode == 0 ? 0 : 1;
        });
        command.Add(commitCmd);

        // undo last (revert)
        var lastCmd = new Command("last", "Revert last commit (create new revert commit)");
        lastCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            AnsiConsole.MarkupLine("[yellow]⚠ This will create a new commit that reverts the last commit.[/]");
            if (!AnsiConsole.Confirm("Proceed?"))
            {
                AnsiConsole.MarkupLine("[yellow]Aborted.[/]");
                return 0;
            }

            var runner = new GitMind.Infrastructure.Git.GitProcessRunner();
            var (exitCode, _, stderr) = await runner.RunAsync("revert --no-edit HEAD", info.RootPath, cancellationToken);
            if (exitCode == 0)
                AnsiConsole.MarkupLine("[green]✓ Last commit reverted.[/]");
            else
                AnsiConsole.Write(new Panel($"[red]{stderr}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
            return exitCode == 0 ? 0 : 1;
        });
        command.Add(lastCmd);

        return command;
    }
}