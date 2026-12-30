using System.CommandLine;
using GitMind.Application.Abstractions;
using GitMind.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace GitMind.CLI.Commands;

public static class ConfigCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("config", "Manage configuration");

        // config show
        var showCmd = new Command("show", "Show current configuration");
        showCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var configFile = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");
            if (!File.Exists(configFile))
            {
                AnsiConsole.MarkupLine("[yellow]⚠ No .gitmind config found. Run 'gitmind init' first.[/]");
                return 1;
            }

            var json = await File.ReadAllTextAsync(configFile, cancellationToken);
            AnsiConsole.Write(new Panel(json)
                .Header("[blue]Configuration[/]")
                .Border(BoxBorder.Rounded));
            return 0;
        });
        command.Add(showCmd);

        // config set
        var setCmd = new Command("set", "Set a configuration value");
        var keyArg = new Argument<string>("key") { Description = "Config key (e.g., ai.api_key)" };
        var valueArg = new Argument<string>("value") { Description = "Config value" };
        var globalOption = new Option<bool>("--global")
        {
            Description = "Set in global config (~/.gitmind/global.json)"
        };
        setCmd.Add(keyArg);
        setCmd.Add(valueArg);
        setCmd.Add(globalOption);
        setCmd.SetAction(async (parseResult, cancellationToken) =>
        {
            var key = parseResult.GetValue(keyArg)!;
            var value = parseResult.GetValue(valueArg)!;
            var isGlobal = parseResult.GetValue(globalOption);

            string configFile;
            if (isGlobal)
            {
                var globalDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gitmind");
                Directory.CreateDirectory(globalDir);
                configFile = Path.Combine(globalDir, "global.json");
                if (!File.Exists(configFile))
                    File.WriteAllText(configFile, "{ \"ai\": { \"provider\": \"gemini\", \"language\": \"fr\", \"api_key\": \"\", \"model\": \"gemini-3-flash-preview\" } }");
            }
            else
            {
                configFile = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");
                if (!File.Exists(configFile))
                {
                    AnsiConsole.MarkupLine("[yellow]⚠ No .gitmind config found. Run 'gitmind init' first.[/]");
                    return 1;
                }
            }

            var json = await File.ReadAllTextAsync(configFile, cancellationToken);
            var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;

            var parts = key.Split('.');
            System.Text.Json.Nodes.JsonNode? current = node;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                current = current![parts[i]];
                if (current is null)
                {
                    AnsiConsole.MarkupLine($"[red]✗ Key not found: {key}[/]");
                    return 1;
                }
            }

            current![parts[^1]] = value;
            var updated = node.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(configFile, updated, cancellationToken);

            AnsiConsole.MarkupLine($"[green]✓ Set {key} = {value} {(isGlobal ? "(global)" : "(project)")}[/]");
            return 0;
        });
        command.Add(setCmd);

        return command;
    }
}