using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class DiffCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("diff", "Show changes in the working directory");
        var stagedOption = new Option<bool>("--staged")
        {
            Description = "Show staged changes"
        };
        command.Add(stagedOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var diffService = services.GetRequiredService<IGitDiffService>();
            var staged = parseResult.GetValue(stagedOption);
            var result = await diffService.GetDiffAsync(staged, null, cancellationToken);

            if (!result.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }

            var dto = result.Value;
            if (dto.Files.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]No changes.[/]");
                return 0;
            }

            var table = new Table();
            table.AddColumn("File");
            table.AddColumn("Change");
            foreach (var f in dto.Files)
            {
                table.AddRow(f.Path, f.ChangeType);
            }
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine($"[dim]+{dto.Insertions} -{dto.Deletions}[/]");
            return 0;
        });

        return command;
    }
}