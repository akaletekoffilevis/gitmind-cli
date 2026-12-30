using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;

namespace GitMind.CLI.Commands;

public static class RootCommandFactory
{
    public static RootCommand Create(IServiceProvider services)
    {
        var rootCommand = new RootCommand("GitMind CLI — AI-Powered Git Workflow Automation");

        rootCommand.Add(StatusCommand.Create(services));
        rootCommand.Add(InitCommand.Create(services));
        rootCommand.Add(ConfigCommand.Create(services));
        rootCommand.Add(DoctorCommand.Create(services));
        rootCommand.Add(AnalyzeCommand.Create(services));
        rootCommand.Add(AutoCommand.Create(services));
        rootCommand.Add(SyncCommand.Create(services));
        rootCommand.Add(PushCommand.Create(services));
        rootCommand.Add(PullCommand.Create(services));
        rootCommand.Add(UndoCommand.Create(services));
        rootCommand.Add(HistoryCommand.Create(services));
        rootCommand.Add(ChangelogCommand.Create(services));
        rootCommand.Add(CompletionCommand.Create(services));
        rootCommand.Add(PrCommand.Create(services));
        rootCommand.Add(UpdateCommand.Create(services));
        rootCommand.Add(DiffCommand.Create(services));
        rootCommand.Add(StageCommand.Create(services));
        rootCommand.Add(CommitCommand.Create(services));
        rootCommand.Add(BranchCommand.Create(services));
        rootCommand.Add(RemoteCommand.Create(services));
        return rootCommand;
    }
}