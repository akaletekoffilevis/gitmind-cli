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
                AnsiConsole.Write(new Panel($"[red]{result.Error}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }

            var dto = result.Value;
            if (dto.Files.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]✓ No changes.[/]");
                return 0;
            }

            var table = new Table().Border(TableBorder.Rounded);
            table.AddColumn("[blue]File[/]");
            table.AddColumn("[blue]Change[/]");
            foreach (var f in dto.Files)
            {
                var color = f.ChangeType switch
                {
                    "Added" => "green",
                    "Modified" => "yellow",
                    "Deleted" => "red",
                    "Renamed" => "cyan",
                    "Untracked" => "grey",
                    _ => "white"
                };
                table.AddRow($"[{color}]{f.Path}[/]", $"[{color}]{f.ChangeType}[/]");
            }
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine($"[dim]+{dto.Insertions} insertions, -{dto.Deletions} deletions[/]");
            return 0;
        });

        return command;
    }
}