using System.CommandLine;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class StageCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("stage", "Stage files for commit");
        var filesArg = new Argument<string[]>("files")
        {
            Description = "Files to stage",
            Arity = ArgumentArity.ZeroOrMore
        };
        var allOption = new Option<bool>("--all")
        {
            Description = "Stage all changes"
        };
        command.Add(filesArg);
        command.Add(allOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null)
            {
                AnsiConsole.MarkupLine("[red]Not a Git repository.[/]");
                return 1;
            }

            var staging = factory.CreateStagingService(info.RootPath);
            var all = parseResult.GetValue(allOption);
            var files = parseResult.GetValue(filesArg) ?? Array.Empty<string>();

            if (all)
            {
                // Stage all: use git add -A via staging with "." 
                await staging.StageFilesAsync(new[] { "." }, cancellationToken);
                AnsiConsole.MarkupLine("[green]All changes staged.[/]");
            }
            else if (files.Length > 0)
            {
                await staging.StageFilesAsync(files, cancellationToken);
                AnsiConsole.MarkupLine($"[green]Staged {files.Length} file(s).[/]");
            }
            else
            {
                AnsiConsole.MarkupLine("[yellow]Specify files or use --all.[/]");
                return 1;
            }

            return 0;
        });

        return command;
    }
}