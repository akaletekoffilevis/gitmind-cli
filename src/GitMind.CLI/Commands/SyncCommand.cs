using System.CommandLine;
using GitMind.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class SyncCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("sync", "Synchronize with remote");

        // sync status
        var statusCmd = new Command("status", "Show sync status");
        statusCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var syncService = services.GetRequiredService<ISyncWorkflowService>();
            var result = await syncService.GetStatusAsync(null, cancellationToken);
            if (!result.IsSuccess)
            {
                AnsiConsole.Write(new Panel($"[red]{result.Error}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            var dto = result.Value;

            var stateColor = dto.State switch
            {
                "UpToDate" => "green",
                "Ahead" => "yellow",
                "Behind" => "red",
                "Diverged" => "red",
                _ => "grey"
            };

            var stateIcon = dto.State switch
            {
                "UpToDate" => "✓",
                "Ahead" => "↑",
                "Behind" => "↓",
                "Diverged" => "⚠",
                _ => "?"
            };

            AnsiConsole.Write(new Panel(
                new Rows(
                    new Markup($"[bold]State:[/] [{stateColor}]{stateIcon} {dto.State}[/]"),
                    new Markup($"[bold]Ahead:[/] {dto.CommitsAhead}"),
                    new Markup($"[bold]Behind:[/] {dto.CommitsBehind}"),
                    new Markup($"[bold]Remote:[/] {dto.RemoteName}"),
                    new Markup($"[bold]Branch:[/] {dto.Branch}")
                ))
                .Header("[blue]Sync Status[/]")
                .Border(BoxBorder.Rounded));
            return 0;
        });
        command.Add(statusCmd);

        // sync push
        var pushCmd = new Command("push", "Push to remote");
        pushCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var syncService = services.GetRequiredService<ISyncWorkflowService>();
            AnsiConsole.MarkupLine("[blue]Pushing...[/]");
            var result = await syncService.PushAsync(null, cancellationToken);
            if (!result.IsSuccess)
            {
                AnsiConsole.Write(new Panel($"[red]{result.Error}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            AnsiConsole.MarkupLine("[green]✓ Pushed successfully.[/]");
            return 0;
        });
        command.Add(pushCmd);

        // sync pull
        var pullCmd = new Command("pull", "Pull from remote");
        pullCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var syncService = services.GetRequiredService<ISyncWorkflowService>();
            AnsiConsole.MarkupLine("[blue]Pulling...[/]");
            var result = await syncService.PullAsync(null, cancellationToken);
            if (!result.IsSuccess)
            {
                AnsiConsole.Write(new Panel($"[red]{result.Error}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            AnsiConsole.MarkupLine("[green]✓ Pulled successfully.[/]");
            return 0;
        });
        command.Add(pullCmd);

        return command;
    }
}