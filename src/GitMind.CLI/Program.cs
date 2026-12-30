using System.CommandLine;
using GitMind.CLI.Commands;
using GitMind.CLI.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Spectre.Console;

namespace GitMind.CLI;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var services = new ServiceCollection();
        services.AddGitMindServices();
        services.AddLogging(b => b.AddConsole());
        var provider = services.BuildServiceProvider();

        // If no arguments provided, enter interactive mode
        if (args.Length == 0)
        {
            return await RunInteractiveMode(provider);
        }

        var rootCommand = RootCommandFactory.Create(provider);
        var parseResult = rootCommand.Parse(args);
        return await parseResult.InvokeAsync();
    }

    private static async Task<int> RunInteractiveMode(IServiceProvider services)
    {
        AnsiConsole.Write(new FigletText("GitMind").Color(Color.Blue));
        AnsiConsole.MarkupLine("[dim]AI-Powered Git Workflow Automation[/]");
        AnsiConsole.WriteLine();

        while (true)
        {
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("What would you like to do?")
                    .AddChoices(new[]
                    {
                        "Analyze changes (diff)",
                        "Stage files",
                        "Create commit",
                        "Run auto workflow",
                        "Sync with remote",
                        "Show history",
                        "Manage branches",
                        "Manage remotes",
                        "Show status",
                        "Initialize config",
                        "Exit"
                    }));

            switch (choice)
            {
                case "Analyze changes (diff)":
                    await RunCommand(services, "diff");
                    break;
                case "Stage files":
                    var files = AnsiConsole.Ask<string>("Files to stage (or 'all'):");
                    if (files == "all")
                        await RunCommand(services, "stage --all");
                    else
                        await RunCommand(services, $"stage {files}");
                    break;
                case "Create commit":
                    var message = AnsiConsole.Ask<string>("Commit message (or empty for AI):");
                    if (string.IsNullOrWhiteSpace(message))
                        await RunCommand(services, "commit --ai");
                    else
                        await RunCommand(services, $"commit -m \"{message}\"");
                    break;
                case "Run auto workflow":
                    await RunCommand(services, "auto");
                    break;
                case "Sync with remote":
                    await RunCommand(services, "sync status");
                    break;
                case "Show history":
                    await RunCommand(services, "history");
                    break;
                case "Manage branches":
                    var branchAction = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                            .Title("Branch action:")
                            .AddChoices(new[] { "List", "Create", "Switch", "Delete", "Back" }));
                    switch (branchAction)
                    {
                        case "List": await RunCommand(services, "branch list"); break;
                        case "Create":
                            var newName = AnsiConsole.Ask<string>("New branch name:");
                            await RunCommand(services, $"branch create {newName}");
                            break;
                        case "Switch":
                            var switchName = AnsiConsole.Ask<string>("Branch name:");
                            await RunCommand(services, $"branch switch {switchName}");
                            break;
                        case "Delete":
                            var delName = AnsiConsole.Ask<string>("Branch name:");
                            await RunCommand(services, $"branch delete {delName}");
                            break;
                    }
                    break;
                case "Manage remotes":
                    var remoteAction = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                            .Title("Remote action:")
                            .AddChoices(new[] { "List", "Add", "Check", "Back" }));
                    switch (remoteAction)
                    {
                        case "List": await RunCommand(services, "remote list"); break;
                        case "Add":
                            var rName = AnsiConsole.Ask<string>("Remote name:");
                            var rUrl = AnsiConsole.Ask<string>("Remote URL:");
                            await RunCommand(services, $"remote add {rName} {rUrl}");
                            break;
                        case "Check":
                            var cName = AnsiConsole.Ask<string>("Remote name:");
                            await RunCommand(services, $"remote check {cName}");
                            break;
                    }
                    break;
                case "Show status":
                    await RunCommand(services, "status");
                    break;
                case "Initialize config":
                    await RunCommand(services, "init");
                    break;
                case "Exit":
                    AnsiConsole.MarkupLine("[dim]Goodbye![/]");
                    return 0;
            }

            AnsiConsole.WriteLine();
        }
    }

    private static async Task RunCommand(IServiceProvider services, string commandLine)
    {
        var rootCommand = RootCommandFactory.Create(services);
        var parseResult = rootCommand.Parse(commandLine.Split(' '));
        await parseResult.InvokeAsync();
    }
}