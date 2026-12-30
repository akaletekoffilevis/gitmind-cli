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
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }
            var dto = result.Value;
            AnsiConsole.MarkupLine($"State: {dto.State}");
            AnsiConsole.MarkupLine($"Ahead: {dto.CommitsAhead}, Behind: {dto.CommitsBehind}");
            AnsiConsole.MarkupLine($"Remote: {dto.RemoteName}, Branch: {dto.Branch}");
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
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }
            AnsiConsole.MarkupLine("[green]Pushed successfully.[/]");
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
                AnsiConsole.MarkupLine($"[red]{result.Error}[/]");
                return 1;
            }
            AnsiConsole.MarkupLine("[green]Pulled successfully.[/]");
            return 0;
        });
        command.Add(pullCmd);

        return command;
    }
}