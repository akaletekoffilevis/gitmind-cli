using System.CommandLine;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class RemoteCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("remote", "Manage remotes");

        // remote list
        var listCmd = new Command("list", "List remotes");
        listCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var remoteService = factory.CreateRemoteService(info.RootPath);
            var remotes = await remoteService.ListAsync(cancellationToken);

            if (remotes.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No remotes configured.[/]");
                return 0;
            }

            var table = new Table().Border(TableBorder.Rounded);
            table.AddColumn("[blue]Name[/]");
            table.AddColumn("[blue]Fetch URL[/]");
            table.AddColumn("[blue]Push URL[/]");
            foreach (var r in remotes)
            {
                table.AddRow($"[green]{r.Name}[/]", r.FetchUrl, r.PushUrl);
            }
            AnsiConsole.Write(table);
            return 0;
        });
        command.Add(listCmd);

        // remote add
        var addCmd = new Command("add", "Add a remote");
        var nameArg = new Argument<string>("name") { Description = "Remote name" };
        var urlArg = new Argument<string>("url") { Description = "Remote URL" };
        addCmd.Add(nameArg);
        addCmd.Add(urlArg);
        addCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var name = parseResult.GetValue(nameArg)!;
            var url = parseResult.GetValue(urlArg)!;
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var remoteService = factory.CreateRemoteService(info.RootPath);
            try
            {
                await remoteService.AddAsync(name, url, cancellationToken);
                AnsiConsole.MarkupLine($"[green]✓ Remote '{name}' added.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.Write(new Panel($"[red]{ex.Message}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            return 0;
        });
        command.Add(addCmd);

        // remote check
        var checkCmd = new Command("check", "Check remote connection");
        var checkNameArg = new Argument<string>("name") { Description = "Remote name" };
        checkCmd.Add(checkNameArg);
        checkCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var name = parseResult.GetValue(checkNameArg)!;
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var remoteService = factory.CreateRemoteService(info.RootPath);
            var connected = await remoteService.CheckConnectionAsync(name, cancellationToken);
            if (connected)
                AnsiConsole.MarkupLine($"[green]✓ Remote '{name}' is reachable.[/]");
            else
                AnsiConsole.MarkupLine($"[red]✗ Remote '{name}' is not reachable.[/]");
            return connected ? 0 : 1;
        });
        command.Add(checkCmd);

        return command;
    }
}