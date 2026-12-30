using System.CommandLine;
using System.Text.RegularExpressions;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class BranchCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("branch", "Manage branches");

        // branch list
        var listCmd = new Command("list", "List branches");
        listCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var branchService = factory.CreateBranchService(info.RootPath);
            var branches = await branchService.ListAsync(false, cancellationToken);

            if (branches.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No branches found.[/]");
                return 0;
            }

            var table = new Table().Border(TableBorder.Rounded);
            table.AddColumn("[blue]Branch[/]");
            table.AddColumn("[blue]Current[/]");
            table.AddColumn("[blue]Last Commit[/]");
            foreach (var b in branches)
            {
                var name = b.IsCurrent ? $"[green]* {b.Name}[/]" : $"  {b.Name}";
                var current = b.IsCurrent ? "[green]✓[/]" : "";
                var hash = b.LastCommitHash.Length >= 7 ? b.LastCommitHash[..7] : b.LastCommitHash;
                table.AddRow(name, current, $"[yellow]{hash}[/]");
            }
            AnsiConsole.Write(table);
            return 0;
        });
        command.Add(listCmd);

        // branch create
        var createCmd = new Command("create", "Create a new branch");
        var nameArg = new Argument<string>("name") { Description = "Branch name" };
        createCmd.Add(nameArg);
        createCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var name = parseResult.GetValue(nameArg)!;
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var branchService = factory.CreateBranchService(info.RootPath);
            try
            {
                await branchService.CreateAsync(name, cancellationToken);
                AnsiConsole.MarkupLine($"[green]✓ Branch '{name}' created.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.Write(new Panel($"[red]{ex.Message}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            return 0;
        });
        command.Add(createCmd);

        // branch switch
        var switchCmd = new Command("switch", "Switch to a branch");
        var switchNameArg = new Argument<string>("name") { Description = "Branch name" };
        switchCmd.Add(switchNameArg);
        switchCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var name = parseResult.GetValue(switchNameArg)!;
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var branchService = factory.CreateBranchService(info.RootPath);
            try
            {
                await branchService.SwitchAsync(name, cancellationToken);
                AnsiConsole.MarkupLine($"[green]✓ Switched to '{name}'.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.Write(new Panel($"[red]{ex.Message}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            return 0;
        });
        command.Add(switchCmd);

        // branch delete
        var deleteCmd = new Command("delete", "Delete a branch");
        var deleteNameArg = new Argument<string>("name") { Description = "Branch name" };
        var forceOption = new Option<bool>("--force") { Description = "Force delete" };
        deleteCmd.Add(deleteNameArg);
        deleteCmd.Add(forceOption);
        deleteCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var name = parseResult.GetValue(deleteNameArg)!;
            var force = parseResult.GetValue(forceOption);
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var factory = services.GetRequiredService<IGitServiceFactory>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is null) { AnsiConsole.MarkupLine("[red]✗ Not a Git repository.[/]"); return 1; }

            var branchService = factory.CreateBranchService(info.RootPath);
            try
            {
                await branchService.DeleteAsync(name, force, cancellationToken);
                AnsiConsole.MarkupLine($"[green]✓ Branch '{name}' deleted.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.Write(new Panel($"[red]{ex.Message}[/]")
                    .Header("[red]Error[/]").Border(BoxBorder.Rounded));
                return 1;
            }
            return 0;
        });
        command.Add(deleteCmd);

        return command;
    }
}