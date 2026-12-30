using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class CompletionCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("completion", "Generate shell completion script");

        var shellArg = new Argument<string>("shell")
        {
            Description = "Shell type: bash, zsh, powershell, fish"
        };
        command.Add(shellArg);

        command.SetAction((parseResult, cancellationToken) =>
        {
            var shell = parseResult.GetValue(shellArg)?.ToLowerInvariant() ?? "bash";

            var completions = shell switch
            {
                "bash" => BashCompletion(),
                "zsh" => ZshCompletion(),
                "powershell" => PowerShellCompletion(),
                "fish" => FishCompletion(),
                _ => null
            };

            if (completions is null)
            {
                AnsiConsole.MarkupLine($"[red]Unsupported shell: {shell}[/]");
                AnsiConsole.MarkupLine("[dim]Supported: bash, zsh, powershell, fish[/]");
                return Task.FromResult(1);
            }

            Console.WriteLine(completions);
            return Task.FromResult(0);
        });

        return command;
    }

    private static string BashCompletion() => """
        _gitmind_completions() {
            local cur="${COMP_WORDS[COMP_CWORD]}"
            local commands="init config status diff stage commit analyze auto sync push pull undo history pr update branch remote doctor changelog completion"
            COMPREPLY=( $(compgen -W "$commands" -- "$cur") )
        }
        complete -F _gitmind_completions gitmind
        """;

    private static string ZshCompletion() => """
        #compdef gitmind
        _gitmind() {
            local -a commands
            commands=(
                'init:Initialize GitMind configuration'
                'config:Manage configuration'
                'status:Show repository status'
                'diff:Show changes'
                'stage:Stage files'
                'commit:Create a commit'
                'analyze:Analyze changes with AI'
                'auto:Run automated workflow'
                'sync:Synchronize with remote'
                'push:Push to remote'
                'pull:Pull from remote'
                'undo:Undo operations'
                'history:Show commit history'
                'pr:Manage Pull Requests'
                'update:Check for updates'
                'branch:Manage branches'
                'remote:Manage remotes'
                'doctor:Diagnose environment'
                'changelog:Generate changelog'
                'completion:Generate shell completion'
            )
            _describe 'command' commands
        }
        compdef _gitmind gitmind
        """;

    private static string PowerShellCompletion() => """
        Register-ArgumentCompleter -Native -CommandName gitmind -ScriptBlock {
            param($wordToComplete, $commandAst, $cursorPosition)
            $commands = @('init','config','status','diff','stage','commit','analyze','auto','sync','push','pull','undo','history','pr','update','branch','remote','doctor','changelog','completion')
            $commands | Where-Object { $_ -like "$wordToComplete*" } | ForEach-Object {
                [System.Management.Automation.CompletionResult]::new($_, $_, 'ParameterValue', $_)
            }
        }
        """;

    private static string FishCompletion() => """
        complete -c gitmind -f
        complete -c gitmind -n '__fish_use_subcommand' -a 'init' -d 'Initialize config'
        complete -c gitmind -n '__fish_use_subcommand' -a 'status' -d 'Repository status'
        complete -c gitmind -n '__fish_use_subcommand' -a 'diff' -d 'Show changes'
        complete -c gitmind -n '__fish_use_subcommand' -a 'commit' -d 'Create commit'
        complete -c gitmind -n '__fish_use_subcommand' -a 'auto' -d 'Automated workflow'
        complete -c gitmind -n '__fish_use_subcommand' -a 'push' -d 'Push to remote'
        complete -c gitmind -n '__fish_use_subcommand' -a 'pull' -d 'Pull from remote'
        complete -c gitmind -n '__fish_use_subcommand' -a 'doctor' -d 'Diagnose environment'
        """;
}