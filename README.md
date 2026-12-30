# GitMind CLI

AI-Powered Git Workflow Automation 

[![CI/CD](https://github.com/akaletekoffilevis/gitmind-cli/actions/workflows/ci-cd.yml/badge.svg)](https://github.com/akaletekoffilevis/gitmind-cli/actions/workflows/ci-cd.yml)
[![GitHub Pages](https://img.shields.io/badge/docs-GitHub%20Pages-blue)](https://akaletekoffilevis.github.io/gitmind-cli/)
[![NuGet](https://img.shields.io/nuget/v/GitMind.CLI)](https://www.nuget.org/packages/GitMind.CLI)
[![npm](https://img.shields.io/npm/v/@akaletekoffilevis/gitmind-cli)](https://www.npmjs.com/package/@akaletekoffilevis/gitmind-cli)

## Overview

GitMind CLI is an intelligent assistant for Git workflow automation. It combines Git operations with AI to generate professional commit messages, analyze changes, manage branches, and automate your entire Git workflow.

##  Installation

### Via .NET Tool
```bash
dotnet tool install --global GitMind.CLI
```

### Via npm
```bash
npm install -g @akaletekoffilevis/gitmind-cli
```

## Quick Start
```bash
cd your-project
gitmind init
gitmind config set ai.api_key YOUR_GEMINI_KEY
gitmind auto
```

## Commands

| Command | Description |
|---|---|
| `gitmind` | Interactive mode |
| `gitmind init` | Initialize config |
| `gitmind config show/set` | Manage configuration |
| `gitmind status` | Repository status |
| `gitmind diff [--staged]` | Show changes |
| `gitmind stage <files> [--all]` | Stage files |
| `gitmind commit [-m msg] [--ai] [-y]` | Create commit |
| `gitmind analyze [--staged]` | AI analysis |
| `gitmind auto [--dry-run] [-y]` | Automated workflow |
| `gitmind sync status/push/pull` | Synchronization |
| `gitmind push / pull` | Push/Pull |
| `gitmind undo staging/commit/last` | Undo operations |
| `gitmind history [-n N]` | Commit history |
| `gitmind pr analyze/generate/create` | Pull Requests |
| `gitmind update [--check]` | Check updates |
| `gitmind branch ...` | Branch management |
| `gitmind remote ...` | Remote management |

## AI Providers

- **Gemini** (default): `gitmind config set ai.provider gemini`
- **OpenAI**: `gitmind config set ai.provider openai`
- **Anthropic**: `gitmind config set ai.provider anthropic`

## Documentation

Full documentation: https://akaletekoffilevis.github.io/gitmind-cli/

## License

MIT