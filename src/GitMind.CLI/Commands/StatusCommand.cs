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
                AnsiConsole.Write(new Panel($"[red]{result.Error}[/]")
                    .Header("[red]Error[/]")
                    .Border(BoxBorder.Rounded));
                return 1;
            }

            var dto = result.Value;

            // Status indicator
            var stateColor = dto.State.ToString() switch
            {
                "Clean" => "green",
                "Dirty" => "yellow",
                "NoCommits" => "grey",
                "DetachedHead" => "red",
                _ => "white"
            };

            var stateIcon = dto.State.ToString() switch
            {
                "Clean" => "✓",
                "Dirty" => "●",
                "NoCommits" => "○",
                "DetachedHead" => "⚠",
                _ => "?"
            };

            var panel = new Panel(
                new Rows(
                    new Markup($"[bold]Branch:[/] [{stateColor}]{dto.Branch}[/]"),
                    new Markup($"[bold]State:[/] [{stateColor}]{stateIcon} {dto.State}[/]"),
                    new Markup($"[bold]Staged:[/] {dto.StagedCount}"),
                    new Markup($"[bold]Modified:[/] {dto.ModifiedCount}"),
                    new Markup($"[bold]Untracked:[/] {dto.UntrackedCount}")
                )
            )
            .Header("[blue]Repository Status[/]")
            .Border(BoxBorder.Rounded)
            .BorderStyle(new Style(Color.Blue));

            AnsiConsole.Write(panel);
            return 0;
        });

        return command;
    }
}