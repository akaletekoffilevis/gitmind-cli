using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class CommitCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("commit", "Create a commit");
        var messageOption = new Option<string?>("-m")
        {
            Description = "Commit message"
        };
        var aiOption = new Option<bool>("--ai")
        {
            Description = "Generate commit message with AI"
        };
        var yesOption = new Option<bool>("-y", "--yes")
        {
            Description = "Skip confirmation prompts"
        };
        command.Add(messageOption);
        command.Add(aiOption);
        command.Add(yesOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var commitService = services.GetRequiredService<IGitCommitWorkflowService>();
            var diffService = services.GetRequiredService<IGitDiffService>();
            var aiService = services.GetRequiredService<IAIAnalysisService>();

            var message = parseResult.GetValue(messageOption);
            var useAi = parseResult.GetValue(aiOption);
            var yes = parseResult.GetValue(yesOption);

            if (string.IsNullOrWhiteSpace(message) || useAi)
            {
                var diffResult = await diffService.GetDiffAsync(false, null, cancellationToken);
                if (!diffResult.IsSuccess || diffResult.Value.Files.Count == 0)
                {
                    AnsiConsole.MarkupLine("[yellow]No changes to commit.[/]");
                    return 1;
                }

                AnsiConsole.MarkupLine("[blue]Generating commit message with AI...[/]");
                var genResult = await aiService.GenerateCommitMessageAsync(diffResult.Value.RawDiff, "", cancellationToken);
                if (!genResult.IsSuccess)
                {
                    AnsiConsole.MarkupLine($"[red]{genResult.Error}[/]");
                    return 1;
                }

                // Stage all changes
                var detector = services.GetRequiredService<IGitRepositoryDetector>();
                var factory = services.GetRequiredService<IGitServiceFactory>();
                var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
                if (info is not null)
                {
                    var staging = factory.CreateStagingService(info.RootPath);
                    await staging.StageFilesAsync(diffResult.Value.Files.Select(f => f.Path), cancellationToken);
                }

                message = genResult.Value;
                AnsiConsole.Write(new Panel($"[bold]{message}[/]")
                    .Header("[blue]Suggested Commit[/]")
                    .Border(BoxBorder.Rounded));
                AnsiConsole.WriteLine();

                if (!yes)
                {
                    try
                    {
                        var confirm = AnsiConsole.Prompt(
                            new SelectionPrompt<string>()
                                .Title("What would you like to do?")
                                .AddChoices(new[] { "Confirm", "Edit", "Regenerate", "Cancel" }));

                        switch (confirm)
                        {
                            case "Edit":
                                message = AnsiConsole.Ask<string>("Commit message:", message!);
                                break;
                            case "Regenerate":
                                AnsiConsole.MarkupLine("[blue]Regenerating...[/]");
                                genResult = await aiService.GenerateCommitMessageAsync(diffResult.Value.RawDiff, "", cancellationToken);
                                if (genResult.IsSuccess) message = genResult.Value;
                                break;
                            case "Cancel":
                                AnsiConsole.MarkupLine("[yellow]Commit cancelled.[/]");
                                return 0;
                        }
                    }
                    catch (NotSupportedException)
                    {
                        AnsiConsole.MarkupLine("[dim]Non-interactive: auto-confirming.[/]");
                    }
                }
            }

            var result = await commitService.CommitAsync(message!, cancellationToken);

            if (!result.IsSuccess)
            {
                AnsiConsole.Write(new Panel($"[red]{result.Error}[/]")
                    .Header("[red]Error[/]")
                    .Border(BoxBorder.Rounded));
                return 1;
            }

            var dto = result.Value;
            var hash = dto.Hash.Length >= 7 ? dto.Hash[..7] : dto.Hash;
            AnsiConsole.Write(new Panel(
                $"[green]Hash:[/] {hash}\n[dim]{dto.Message}[/]\n[dim]{dto.FilesChanged} file(s) changed[/]")
                .Header("[green]Commit Created[/]")
                .Border(BoxBorder.Rounded));
            return 0;
        });

        return command;
    }
}