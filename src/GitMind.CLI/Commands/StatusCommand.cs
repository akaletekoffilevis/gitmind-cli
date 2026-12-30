using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class StatusCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("status", "Show the status of the current Git repository");

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var repoService = services.GetRequiredService<IRepositoryService>();
            var result = await repoService.GetCurrentRepositoryAsync(null, cancellationToken);

            if (!result.IsSuccess)
            {
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }

            var dto = result.Value;
            var table = new Table();
            table.AddColumn("Property");
            table.AddColumn("Value");
            table.AddRow("Branch", dto.Branch);
            table.AddRow("State", dto.State.ToString());
            table.AddRow("Staged", dto.StagedCount.ToString());
            table.AddRow("Modified", dto.ModifiedCount.ToString());
            table.AddRow("Untracked", dto.UntrackedCount.ToString());

            AnsiConsole.Write(table);
            return 0;
        });

        return command;
    }
}