using System.CommandLine;
using GitMind.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class PushCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("push", "Push to remote");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var syncService = services.GetRequiredService<ISyncWorkflowService>();
            await AnsiConsole.Status()
                .StartAsync("[blue]Pushing...[/]", async ctx =>
                {
                    ctx.Spinner(Spinner.Known.Dots);
                });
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
        return command;
    }
}

public static class PullCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("pull", "Pull from remote");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var syncService = services.GetRequiredService<ISyncWorkflowService>();
            await AnsiConsole.Status()
                .StartAsync("[blue]Pulling...[/]", async ctx =>
                {
                    ctx.Spinner(Spinner.Known.Dots);
                });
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
        return command;
    }
}