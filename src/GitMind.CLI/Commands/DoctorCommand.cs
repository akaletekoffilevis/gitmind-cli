using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Nodes;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class DoctorCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("doctor", "Diagnose environment and configuration");

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            AnsiConsole.MarkupLine("[bold]GitMind Doctor[/]");
            AnsiConsole.WriteLine();

            int issues = 0;

            // Check Git
            AnsiConsole.Markup("[blue]Git: [/]");
            var runner = new GitMind.Infrastructure.Git.GitProcessRunner();
            var (gitExit, gitOut, _) = await runner.RunAsync("--version", ".", cancellationToken);
            if (gitExit == 0)
                AnsiConsole.MarkupLine($"[green]✓ {gitOut}[/]");
            else
            {
                AnsiConsole.MarkupLine("[red]✗ Git not found[/]");
                issues++;
            }

            // Check .NET
            AnsiConsole.Markup("[blue].NET: [/]");
            AnsiConsole.MarkupLine($"[green]✓ {Environment.Version}[/]");

            // Check repository
            AnsiConsole.Markup("[blue]Repository: [/]");
            var detector = services.GetRequiredService<IGitRepositoryDetector>();
            var info = await detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
            if (info is not null)
                AnsiConsole.MarkupLine($"[green]✓ {info.RootPath} (branch: {info.Branch})[/]");
            else
            {
                AnsiConsole.MarkupLine("[yellow]⚠ Not in a Git repository[/]");
            }

            // Check .gitmind config
            AnsiConsole.Markup("[blue]Config: [/]");
            var configFile = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");
            var globalConfigFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gitmind", "global.json");

            string? configPath = null;
            if (File.Exists(configFile))
            {
                // Check if project config has API key
                try
                {
                    var json = File.ReadAllText(configFile);
                    var node = System.Text.Json.Nodes.JsonNode.Parse(json);
                    var hasKey = !string.IsNullOrEmpty(node?["ai"]?["api_key"]?.GetValue<string>());
                    if (hasKey) configPath = configFile;
                }
                catch { }
            }
            if (configPath is null && File.Exists(globalConfigFile)) configPath = globalConfigFile;

            if (configPath is not null)
            {
                try
                {
                    var json = File.ReadAllText(configPath);
                    var node = System.Text.Json.Nodes.JsonNode.Parse(json);
                    var provider = node?["ai"]?["provider"]?.GetValue<string>() ?? "unknown";
                    var hasKey = !string.IsNullOrEmpty(node?["ai"]?["api_key"]?.GetValue<string>());
                    var location = configPath == globalConfigFile ? "global" : "project";
                    AnsiConsole.MarkupLine($"[green]✓ .gitmind found ({location}) (provider: {provider}, API key: {(hasKey ? "set" : "NOT SET")})[/]");
                    if (!hasKey) issues++;
                }
                catch
                {
                    AnsiConsole.MarkupLine("[red]✗ Config is invalid JSON[/]");
                    issues++;
                }
            }
            else
            {
                AnsiConsole.MarkupLine("[yellow]⚠ No .gitmind config (run 'gitmind init')[/]");
            }

            // Check AI connection
            AnsiConsole.Markup("[blue]AI: [/]");
            if (configPath is not null)
            {
                try
                {
                    var json = File.ReadAllText(configPath);
                    var node = System.Text.Json.Nodes.JsonNode.Parse(json);
                    var apiKey = node?["ai"]?["api_key"]?.GetValue<string>() ?? "";
                    var provider = node?["ai"]?["provider"]?.GetValue<string>() ?? "gemini";
                    if (!string.IsNullOrEmpty(apiKey))
                    {
                        var factory = services.GetRequiredService<GitMind.Domain.Interfaces.IAIProviderFactory>();
                        var model = node?["ai"]?["model"]?.GetValue<string>() ?? "";
                        var aiProvider = factory.Create(provider, apiKey, model);
                        var response = await aiProvider.GenerateAsync(
                            new GitMind.Domain.Entities.AIRequest("Reply with OK", "Test"), cancellationToken);
                        if (response.Success)
                            AnsiConsole.MarkupLine($"[green]✓ {provider} connected[/]");
                        else
                        {
                            AnsiConsole.MarkupLine($"[red]✗ {provider}: {response.Error}[/]");
                            issues++;
                        }
                    }
                    else
                    {
                        AnsiConsole.MarkupLine("[yellow]⚠ No API key configured[/]");
                    }
                }
                catch (Exception ex)
                {
                    AnsiConsole.MarkupLine($"[red]✗ Error: {ex.Message}[/]");
                    issues++;
                }
            }
            else
            {
                AnsiConsole.MarkupLine("[yellow]⚠ Skipped (no config)[/]");
            }

            // Check remote
            if (info is not null)
            {
                AnsiConsole.Markup("[blue]Remote: [/]");
                var factory = services.GetRequiredService<GitMind.Domain.Interfaces.IGitServiceFactory>();
                var remoteService = factory.CreateRemoteService(info.RootPath);
                var remotes = await remoteService.ListAsync(cancellationToken);
                if (remotes.Count > 0)
                    AnsiConsole.MarkupLine($"[green]✓ {remotes.Count} remote(s): {string.Join(", ", remotes.Select(r => r.Name))}[/]");
                else
                    AnsiConsole.MarkupLine("[yellow]⚠ No remotes configured[/]");
            }

            AnsiConsole.WriteLine();
            if (issues == 0)
                AnsiConsole.MarkupLine("[green bold]All checks passed! ✓[/]");
            else
                AnsiConsole.MarkupLine($"[yellow bold]{issues} issue(s) found.[/]");

            return issues > 0 ? 1 : 0;
        });

        return command;
    }
}