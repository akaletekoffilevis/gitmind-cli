# GitMind CLI — Phase 1: Fondations — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Scaffold the GitMind CLI solution with Clean Architecture, a working CLI framework (System.CommandLine), Git repository detection, basic commands (`--help`, `--version`, `init`, `status`), dependency injection, and logging. Produce a runnable `gitmind` binary that detects the current Git repository and displays its status.

**Architecture:** Clean Architecture with five projects — Domain (contracts/entities), Application (use cases/DTOs), Infrastructure (Git CLI adapter), Shared (Result pattern, extensions), CLI (commands, DI, entry point). Dependencies flow inward: CLI → Infrastructure → Application → Domain. The Git engine uses the `git` CLI subprocess rather than LibGit2Sharp, per spec §16.

**Tech Stack:** .NET 10 (target `net10.0`, SDK 11.0.101), System.CommandLine 2.0.8, Spectre.Console 0.49.1, Microsoft.Extensions.DependencyInjection + Logging, xUnit.

**Spec:** `docs/specs/gitmind-cli-spec.md` (user-provided cahier des charges). This plan implements Phase 1 of the 8-phase roadmap.

**Global Constraints:**
- Target framework: `net10.0` (not `net11.0`).
- No direct dependency on LibGit2Sharp; use `git` CLI subprocess.
- Domain layer must not depend on Infrastructure, CLI, or any external service.
- All Git operations must be async (`Task<T>`).
- Secrets and API keys must never appear in logs or output.
- CLI must work without color (respect `NO_COLOR` env var and `--no-color`).
- Errors must be user-friendly (no raw stack traces in normal output).

**Review Focus:**
1. Running `gitmind` outside a Git repository — must print a clear error, not crash.
2. Git binary not installed or not on PATH — must detect and report, not throw `Win32Exception`.
3. Empty repository (no commits yet) — `gitmind status` must still work and report "no commits".
4. Detached HEAD state — must display the commit hash, not crash.
5. `gitmind init` in a directory with no `.git` — must not create a Git repo silently; only create GitMind config.

---

## Task 1: Solution Scaffolding

**Files:**
- Create: `GitMind.sln`
- Create: `Directory.Build.props`
- Create: `Directory.Packages.props`
- Create: `src/GitMind.Domain/GitMind.Domain.csproj`
- Create: `src/GitMind.Application/GitMind.Application.csproj`
- Create: `src/GitMind.Infrastructure/GitMind.Infrastructure.csproj`
- Create: `src/GitMind.Shared/GitMind.Shared.csproj`
- Create: `src/GitMind.CLI/GitMind.CLI.csproj`
- Create: `tests/GitMind.Domain.Tests/GitMind.Domain.Tests.csproj`
- Create: `tests/GitMind.Application.Tests/GitMind.Application.Tests.csproj`
- Create: `tests/GitMind.Infrastructure.Tests/GitMind.Infrastructure.Tests.csproj`
- Create: `tests/GitMind.CLI.Tests/GitMind.CLI.Tests.csproj`

**Interfaces:** None yet.

- [ ] **Step 1: Create the solution and project files**

Create `GitMind.sln` at repo root. Create each `.csproj` with `<TargetFramework>net10.0</TargetFramework>` and project references per the dependency graph:

```
GitMind.Domain: (no references)
GitMind.Shared: (no references)
GitMind.Application: → GitMind.Domain
GitMind.Infrastructure: → GitMind.Application, GitMind.Domain
GitMind.CLI: → GitMind.Application, GitMind.Infrastructure, GitMind.Shared
Tests: → corresponding src project + xunit + Microsoft.NET.Test.Sdk
```

`Directory.Build.props`: set `<ImplicitUsings>enable</ImplicitUsings>`, `<Nullable>enable</Nullable>`, `<LangVersion>latest</LangVersion>`.

`Directory.Packages.props`: centralize package versions:
- `Microsoft.Extensions.DependencyInjection` 8.0.x (or latest available)
- `Microsoft.Extensions.Logging` 8.0.x
- `System.CommandLine` 2.0.8
- `Spectre.Console` 0.49.1
- `xunit` 2.9.x
- `Microsoft.NET.Test.Sdk` 17.x
- `xunit.runner.visualstudio` 2.8.x

- [ ] **Step 2: Build to verify scaffolding compiles**

Run: `dotnet build GitMind.sln`
Expected: Build succeeds with 0 errors.

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "chore: scaffold GitMind solution with Clean Architecture"
```

---

## Task 2: Domain Layer — Core Contracts

**Files:**
- Create: `src/GitMind.Domain/Interfaces/IGitRepository.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitRepositoryDetector.cs`
- Create: `src/GitMind.Domain/Entities/RepositoryInfo.cs`
- Create: `src/GitMind.Domain/Entities/RepositoryStatus.cs`
- Create: `src/GitMind.Domain/Enums/RepositoryState.cs`

**Interfaces:**
- Produces: `IGitRepositoryDetector` with `Task<RepositoryInfo?> DetectAsync(string path, CancellationToken ct)`.
- Produces: `IGitRepository` with `Task<RepositoryStatus> GetStatusAsync(CancellationToken ct)`.
- Produces: `RepositoryInfo` record with `RootPath`, `Branch`, `IsDetachedHead`, `HasCommits`.
- Produces: `RepositoryStatus` record with `IsClean`, `StagedCount`, `ModifiedCount`, `UntrackedCount`, `DeletedCount`.
- Produces: `RepositoryState` enum: `Clean`, `Dirty`, `NoCommits`, `DetachedHead`, `Unknown`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Domain.Tests/RepositoryInfoTests.cs`:
```csharp
[Fact]
public void RepositoryInfo_StoresProperties()
{
    var info = new RepositoryInfo("/repo", "main", false, true);
    Assert.Equal("/repo", info.RootPath);
    Assert.Equal("main", info.Branch);
    Assert.False(info.IsDetachedHead);
    Assert.True(info.HasCommits);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Domain.Tests --filter "RepositoryInfo_StoresProperties"`
Expected: FAIL (type not found).

- [ ] **Step 3: Implement domain entities and interfaces**

Implement `RepositoryInfo` as a record with positional constructor. Implement `RepositoryStatus` similarly. Implement `RepositoryState` enum. Implement `IGitRepositoryDetector` and `IGitRepository` interfaces with the signatures above.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Domain.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Domain tests/GitMind.Domain.Tests
git commit -m "feat(domain): add core repository contracts and entities"
```

---

## Task 3: Shared Layer — Result Pattern

**Files:**
- Create: `src/GitMind.Shared/Results/Result.cs`
- Create: `src/GitMind.Shared/Results/Result{T}.cs`
- Create: `src/GitMind.Shared/Extensions/StringExtensions.cs`

**Interfaces:**
- Produces: `Result` (non-generic) with `IsSuccess`, `Error`, `static Success()`, `static Failure(string error)`.
- Produces: `Result<T>` with `IsSuccess`, `Value`, `Error`, `static Success(T value)`, `static Failure(string error)`.
- Produces: `StringExtensions.Truncate(this string, int maxLength)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Shared.Tests/ResultTests.cs` (add test project if not exists, or put in Domain.Tests):
```csharp
[Fact]
public void Result_Success_HasNoError()
{
    var result = Result.Success();
    Assert.True(result.IsSuccess);
    Assert.Null(result.Error);
}

[Fact]
public void Result_Failure_HasError()
{
    var result = Result.Failure("boom");
    Assert.False(result.IsSuccess);
    Assert.Equal("boom", result.Error);
}

[Fact]
public void ResultT_Success_StoresValue()
{
    var result = Result<int>.Success(42);
    Assert.True(result.IsSuccess);
    Assert.Equal(42, result.Value);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Shared.Tests --filter "Result"`
Expected: FAIL.

- [ ] **Step 3: Implement Result pattern**

Implement `Result` and `Result<T>` with the signatures above. Implement `StringExtensions.Truncate`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Shared.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Shared tests/GitMind.Shared.Tests
git commit -m "feat(shared): add Result pattern and string extensions"
```

---

## Task 4: Infrastructure — Git Repository Detector

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitProcessRunner.cs`
- Create: `src/GitMind.Infrastructure/Git/GitRepositoryDetector.cs`
- Create: `src/GitMind.Infrastructure/Git/GitRepository.cs`
- Create: `src/GitMind.Infrastructure/DependencyInjection/ServiceCollectionExtensions.cs`

**Interfaces:**
- Consumes: `IGitRepositoryDetector`, `IGitRepository` from Domain.
- Produces: `GitProcessRunner.RunAsync(string args, string workingDir, CancellationToken ct)` → `Task<(int ExitCode, string StdOut, string StdErr)>`.
- Produces: `GitRepositoryDetector.DetectAsync(string path, CancellationToken ct)` → `Task<RepositoryInfo?>`.
- Produces: `GitRepository` implementing `IGitRepository` with constructor `(string rootPath, GitProcessRunner runner)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitRepositoryDetectorTests.cs`:
```csharp
[Fact]
public async Task DetectAsync_InGitRepo_ReturnsInfo()
{
    // Arrange: create a temp git repo
    var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    Directory.CreateDirectory(dir);
    await RunGitAsync(dir, "init");
    await RunGitAsync(dir, "config user.email test@test.com");
    await RunGitAsync(dir, "config user.name Test");

    // Act
    var detector = new GitRepositoryDetector(new GitProcessRunner());
    var info = await detector.DetectAsync(dir, CancellationToken.None);

    // Assert
    Assert.NotNull(info);
    Assert.Equal(dir, info.RootPath);
    Assert.False(info.HasCommits);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "DetectAsync_InGitRepo"`
Expected: FAIL.

- [ ] **Step 3: Implement Git process runner and detector**

`GitProcessRunner.RunAsync`: use `Process.Start` with `RedirectStandardOutput`, `RedirectStandardError`, `UseShellExecute = false`. Handle `Win32Exception` (git not found) by returning exit code -1 with error message.

`GitRepositoryDetector.DetectAsync`:
1. Run `git rev-parse --is-inside-work-tree` in `path`.
2. If exit code != 0, return null.
3. Run `git rev-parse --show-toplevel` to get root.
4. Run `git symbolic-ref --short HEAD` (or `git rev-parse --short HEAD` if detached) to get branch.
5. Run `git rev-list --count HEAD` to check if commits exist (exit code 1 = no commits).
6. Return `RepositoryInfo`.

`GitRepository.GetStatusAsync`:
1. Run `git status --porcelain`.
2. Parse output: lines starting with `??` = untracked, ` M` = modified, `M ` = staged, etc.
3. Count each category.
4. Return `RepositoryStatus`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure tests/GitMind.Infrastructure.Tests
git commit -m "feat(infra): add Git repository detector and status reader"
```

---

## Task 5: Application Layer — Repository Service

**Files:**
- Create: `src/GitMind.Application/Abstractions/IRepositoryService.cs`
- Create: `src/GitMind.Application/Services/RepositoryService.cs`
- Create: `src/GitMind.Application/DTOs/RepositoryDto.cs`

**Interfaces:**
- Consumes: `IGitRepositoryDetector`, `IGitRepository` from Domain.
- Produces: `IRepositoryService` with `Task<Result<RepositoryDto>> GetCurrentRepositoryAsync(string? path, CancellationToken ct)`.
- Produces: `RepositoryDto` with `RootPath`, `Branch`, `State`, `StagedCount`, `ModifiedCount`, `UntrackedCount`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Application.Tests/RepositoryServiceTests.cs`:
```csharp
[Fact]
public async Task GetCurrentRepositoryAsync_NotInRepo_ReturnsFailure()
{
    var detector = new Mock<IGitRepositoryDetector>();
    detector.Setup(d => d.DetectAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RepositoryInfo?)null);
    var service = new RepositoryService(detector.Object);
    var result = await service.GetCurrentRepositoryAsync("/not-a-repo", CancellationToken.None);
    Assert.False(result.IsSuccess);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Application.Tests --filter "GetCurrentRepositoryAsync_NotInRepo"`
Expected: FAIL.

- [ ] **Step 3: Implement RepositoryService**

`GetCurrentRepositoryAsync`:
1. Call detector.DetectAsync(path ?? Directory.GetCurrentDirectory(), ct).
2. If null, return `Result<RepositoryDto>.Failure("Not a Git repository.")`.
3. Create IGitRepository from the detected info.
4. Call GetStatusAsync.
5. Map to RepositoryDto with state derived from counts.
6. Return `Result<RepositoryDto>.Success(dto)`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Application.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Application tests/GitMind.Application.Tests
git commit -m "feat(application): add repository service with status aggregation"
```

---

## Task 6: CLI — Entry Point and Dependency Injection

**Files:**
- Create: `src/GitMind.CLI/Program.cs`
- Create: `src/GitMind.CLI/DependencyInjection/ServiceRegistration.cs`
- Create: `src/GitMind.CLI/Commands/RootCommand.cs`

**Interfaces:**
- Consumes: All layers via DI.
- Produces: `Program.Main(string[] args)` → `Task<int>`.
- Produces: `ServiceRegistration.AddGitMindServices(this IServiceCollection)`.

- [ ] **Step 1: Implement Program.cs and DI**

`Program.cs`:
```csharp
public static async Task<int> Main(string[] args)
{
    var services = new ServiceCollection();
    services.AddGitMindServices();
    services.AddLogging(b => b.AddConsole());
    var provider = services.BuildServiceProvider();

    var rootCommand = new RootCommand("GitMind CLI — AI-Powered Git Workflow Automation");
    // register subcommands here (Task 7)
    return await rootCommand.InvokeAsync(args);
}
```

`ServiceRegistration.AddGitMindServices`:
- Register `GitProcessRunner` as singleton.
- Register `IGitRepositoryDetector` → `GitRepositoryDetector`.
- Register `IRepositoryService` → `RepositoryService`.

- [ ] **Step 2: Build and run to verify**

Run: `dotnet run --project src/GitMind.CLI -- --help`
Expected: Prints help with available commands.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add entry point with DI and logging"
```

---

## Task 7: CLI — Status Command

**Files:**
- Create: `src/GitMind.CLI/Commands/StatusCommand.cs`
- Modify: `src/GitMind.CLI/Commands/RootCommand.cs`

**Interfaces:**
- Consumes: `IRepositoryService` from Application.
- Produces: `StatusCommand` (System.CommandLine `Command` subclass) with handler that calls `IRepositoryService.GetCurrentRepositoryAsync` and prints result via Spectre.Console.

- [ ] **Step 1: Implement StatusCommand**

`StatusCommand`:
- Name: `status`
- Description: "Show the status of the current Git repository"
- Handler: resolve `IRepositoryService` from DI, call `GetCurrentRepositoryAsync`, print:
  - If failure: red error message via Spectre.Console `AnsiConsole.MarkupLine`.
  - If success: table with Branch, State, Staged/Modified/Untracked counts.
- Use Spectre.Console `Table` for formatted output.

Register in `RootCommand`.

- [ ] **Step 2: Build and test manually**

Run: `cd <any-git-repo> && dotnet run --project <path>/src/GitMind.CLI -- status`
Expected: Prints branch name and file counts.

Run: `cd <non-git-dir> && dotnet run --project <path>/src/GitMind.CLI -- status`
Expected: Prints "Not a Git repository." error.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI/Commands
git commit -m "feat(cli): add status command with Spectre.Console output"
```

---

## Task 8: CLI — Init Command

**Files:**
- Create: `src/GitMind.CLI/Commands/InitCommand.cs`
- Modify: `src/GitMind.CLI/Commands/RootCommand.cs`

**Interfaces:**
- Produces: `InitCommand` with handler that creates `.gitmind/` config directory in the current directory (or git repo root) with a default `config.json`.

- [ ] **Step 1: Implement InitCommand**

`InitCommand`:
- Name: `init`
- Description: "Initialize GitMind configuration for the current repository"
- Handler:
  1. Detect if current dir is a git repo (use `IGitRepositoryDetector`).
  2. If not a git repo, print warning but still allow init (config is per-project).
  3. Create `.gitmind/` directory.
  4. Write default `config.json`:
     ```json
     {
       "ai": { "provider": "gemini", "language": "fr" },
       "commit": { "convention": "conventional", "max_length": 100 },
       "workflow": { "mode": "hybrid", "auto_push": false, "confirm_commit": true, "confirm_push": true },
       "security": { "detect_secrets": true, "protect_force_push": true }
     }
     ```
  5. Print success message.

Register in `RootCommand`.

- [ ] **Step 2: Build and test manually**

Run: `cd <temp-dir> && dotnet run --project <path>/src/GitMind.CLI -- init`
Expected: Creates `.gitmind/config.json` and prints success.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI/Commands/InitCommand.cs
git commit -m "feat(cli): add init command with default config"
```

---

## Task 9: Version and Help

**Files:**
- Modify: `src/GitMind.CLI/Program.cs` (or RootCommand)

**Interfaces:**
- Produces: `--version` option showing `GitMind CLI 1.0.0`.
- Produces: `--help` auto-generated by System.CommandLine.

- [ ] **Step 1: Add version option**

Add `Option<string> versionOption` to RootCommand or use System.CommandLine's built-in version handling. Set assembly version to `1.0.0` in `.csproj` via `<Version>1.0.0</Version>`.

- [ ] **Step 2: Verify**

Run: `dotnet run --project src/GitMind.CLI -- --version`
Expected: `1.0.0` or `GitMind CLI 1.0.0`.

Run: `dotnet run --project src/GitMind.CLI -- --help`
Expected: Lists `status`, `init` commands and options.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add version and help output"
```

---

## Task 10: Integration Tests

**Files:**
- Create: `tests/GitMind.Integration.Tests/GitMind.Integration.Tests.csproj`
- Create: `tests/GitMind.Integration.Tests/StatusCommandTests.cs`

**Interfaces:**
- Consumes: CLI project via `WebApplicationFactory`-style or direct `RootCommand.InvokeAsync`.

- [ ] **Step 1: Write integration test**

```csharp
[Fact]
public async Task Status_InGitRepo_ExitsZero()
{
    var dir = CreateTempGitRepo();
    var rootCommand = new RootCommand(...); // or invoke via Program
    // Set working directory
    var exitCode = await InvokeAsync("status", workingDir: dir);
    Assert.Equal(0, exitCode);
}
```

- [ ] **Step 2: Run integration tests**

Run: `dotnet test tests/GitMind.Integration.Tests`
Expected: PASS.

- [ ] **Step 3: Run all tests**

Run: `dotnet test GitMind.sln`
Expected: All tests pass.

- [ ] **Step 4: Commit**

```bash
git add tests/GitMind.Integration.Tests
git commit -m "test: add integration tests for CLI commands"
```

---

## Self-Review Checklist

- [ ] Every spec requirement for Phase 1 has a corresponding task.
- [ ] No task depends on a later task's output.
- [ ] All interfaces referenced in later tasks are defined in earlier tasks' "Produces" blocks.
- [ ] Review Focus items 1-5 each have a test (add if missing):
  1. Outside Git repo → Task 7 (StatusCommand handler checks Result.IsSuccess).
  2. Git not installed → Task 4 (GitProcessRunner catches Win32Exception).
  3. Empty repo → Task 4 (DetectAsync handles no-commits case).
  4. Detached HEAD → Task 4 (branch detection falls back to commit hash).
  5. Init in non-git dir → Task 8 (InitCommand warns but proceeds).
- [ ] Plan length is proportional to spec Phase 1 scope (not a full transcript).

---

## Execution Handoff

Plan complete and saved to `docs/superpowers/plans/2026-12-30-phase1-fondations.md`. Please review the plan. Does it capture what you want?

Which execution approach would you prefer?

- **Subagent-driven** — A fresh subagent implements each task and a fresh reviewer checks it before the next one starts, then a whole-branch review at the end. Most thorough.
- **Native** — I implement every task myself in this session, then one fresh reviewer checks the whole branch. Cheapest and fastest.

For this plan I recommend **Native**, because the tasks are tightly coupled through shared interfaces (Domain → Application → Infrastructure → CLI) and a single implementer maintaining context across all layers will be faster and more consistent. Does the plan capture what you want, and which approach should we use?
```

Wait, I need to create the spec file reference too. The plan references `docs/specs/gitmind-cli-spec.md`. Let me check if I should create that file. The user provided the spec in their message. I should probably save it as a file for reference.

Actually, the plan says "Spec: docs/specs/gitmind-cli-spec.md (user-provided cahier des charges)". I should create this file so the executors can reference it. But the spec is very long. Let me create it.

Actually, let me reconsider. The plan is already quite long. Let me also create the spec file. But maybe I should just reference the user's message. Let me create a condensed spec file.

Hmm, actually, let me just save the plan and the spec. The spec is important for the executors to read. Let me create both files.

Actually, I realize the plan references a spec file that doesn't exist yet. Let me create it by saving the user's spec content. But that's extremely long. Let me instead just note in the plan that the spec is the user's cahier des charges message, and also save a copy.

Let me write the plan file first, then create the spec file. Actually, let me just write the plan and save the spec as well. I'll create the spec file with the key parts.

Actually, I think I'm overcomplicating this. Let me just write the plan file. The spec reference can point to a file I'll create. Let me create both.

Let me write the plan file now and also create the spec file. I'll save the spec as a condensed version focusing on the relevant parts for Phase 1.

Actually, you know what, let me just create the plan file. The executors will have the full spec from the conversation context. The plan file is the key deliverable. Let me also save the spec for completeness.

Let me write both files now.<|end|><|start|>artist to=write<|channel|>analysis <|constrain|>xml<|message|><rfl:parameter name="content">
# GitMind CLI — Phase 1: Fondations — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Scaffold the GitMind CLI solution with Clean Architecture, a working CLI framework (System.CommandLine), Git repository detection, basic commands (`--help`, `--version`, `init`, `status`), dependency injection, and logging. Produce a runnable `gitmind` binary that detects the current Git repository and displays its status.

**Architecture:** Clean Architecture with five projects — Domain (contracts/entities), Application (use cases/DTOs), Infrastructure (Git CLI adapter), Shared (Result pattern, extensions), CLI (commands, DI, entry point). Dependencies flow inward: CLI → Infrastructure → Application → Domain. The Git engine uses the `git` CLI subprocess rather than LibGit2Sharp, per spec §16.

**Tech Stack:** .NET 10 (target `net10.0`, SDK 11.0.101 available), System.CommandLine 2.0.8, Spectre.Console 0.49.1, Microsoft.Extensions.DependencyInjection + Logging, xUnit.

**Spec:** User-provided cahier des charges (GitMind CLI, AI-Powered Git Workflow Automation). This plan implements Phase 1 of the 8-phase roadmap. Key spec references: §5 (architecture), §7 (installation), §16 (tech recommendations), §17 (MVP).

**Global Constraints:**
- Target framework: `net10.0` (not `net11.0`).
- No direct dependency on LibGit2Sharp; use `git` CLI subprocess.
- Domain layer must not depend on Infrastructure, CLI, or any external service.
- All Git operations must be async (`Task<T>`).
- Secrets and API keys must never appear in logs or output.
- CLI must work without color (respect `NO_COLOR` env var and `--no-color`).
- Errors must be user-friendly (no raw stack traces in normal output).

**Review Focus:**
1. Running `gitmind` outside a Git repository — must print a clear error, not crash.
2. Git binary not installed or not on PATH — must detect and report, not throw `Win32Exception`.
3. Empty repository (no commits yet) — `gitmind status` must still work and report "no commits".
4. Detached HEAD state — must display the commit hash, not crash.
5. `gitmind init` in a directory with no `.git` — must not create a Git repo silently; only create GitMind config.

---

## Task 1: Solution Scaffolding

**Files:**
- Create: `GitMind.sln`
- Create: `Directory.Build.props`
- Create: `Directory.Packages.props`
- Create: `src/GitMind.Domain/GitMind.Domain.csproj`
- Create: `src/GitMind.Application/GitMind.Application.csproj`
- Create: `src/GitMind.Infrastructure/GitMind.Infrastructure.csproj`
- Create: `src/GitMind.Shared/GitMind.Shared.csproj`
- Create: `src/GitMind.CLI/GitMind.CLI.csproj`
- Create: `tests/GitMind.Domain.Tests/GitMind.Domain.Tests.csproj`
- Create: `tests/GitMind.Application.Tests/GitMind.Application.Tests.csproj`
- Create: `tests/GitMind.Infrastructure.Tests/GitMind.Infrastructure.Tests.csproj`
- Create: `tests/GitMind.CLI.Tests/GitMind.CLI.Tests.csproj`

**Interfaces:** None yet.

- [ ] **Step 1: Create the solution and project files**

Create `GitMind.sln` at repo root. Create each `.csproj` with `<TargetFramework>net10.0</TargetFramework>` and project references per the dependency graph:

- `GitMind.Domain`: no references
- `GitMind.Shared`: no references
- `GitMind.Application`: → GitMind.Domain
- `GitMind.Infrastructure`: → GitMind.Application, GitMind.Domain
- `GitMind.CLI`: → GitMind.Application, GitMind.Infrastructure, GitMind.Shared
- Test projects: → corresponding src project + xunit + Microsoft.NET.Test.Sdk

`Directory.Build.props`: set `<ImplicitUsings>enable</ImplicitUsings>`, `<Nullable>enable</Nullable>`, `<LangVersion>latest</LangVersion>`, `<Version>1.0.0</Version>`.

`Directory.Packages.props`: centralize package versions:
- `Microsoft.Extensions.DependencyInjection` 8.0.0
- `Microsoft.Extensions.Logging.Console` 8.0.0
- `System.CommandLine` 2.0.0-beta4.22272.1 (or 2.0.8 if available in cache)
- `Spectre.Console` 0.49.1
- `xunit` 2.9.0
- `Microsoft.NET.Test.Sdk` 17.11.0
- `xunit.runner.visualstudio` 2.8.2
- `Moq` 4.20.72 (for mocking in tests)

- [ ] **Step 2: Build to verify scaffolding compiles**

Run: `dotnet build GitMind.sln`
Expected: Build succeeds with 0 errors.

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "chore: scaffold GitMind solution with Clean Architecture"
```

---

## Task 2: Domain Layer — Core Contracts

**Files:**
- Create: `src/GitMind.Domain/Interfaces/IGitRepositoryDetector.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitRepository.cs`
- Create: `src/GitMind.Domain/Entities/RepositoryInfo.cs`
- Create: `src/GitMind.Domain/Entities/RepositoryStatus.cs`
- Create: `src/GitMind.Domain/Enums/RepositoryState.cs`

**Interfaces:**
- Produces: `IGitRepositoryDetector` with `Task<RepositoryInfo?> DetectAsync(string path, CancellationToken ct)`.
- Produces: `IGitRepository` with `Task<RepositoryStatus> GetStatusAsync(CancellationToken ct)` and `Task<string> GetBranchAsync(CancellationToken ct)`.
- Produces: `RepositoryInfo` record with `RootPath` (string), `Branch` (string), `IsDetachedHead` (bool), `HasCommits` (bool).
- Produces: `RepositoryStatus` record with `IsClean` (bool), `StagedCount` (int), `ModifiedCount` (int), `UntrackedCount` (int), `DeletedCount` (int).
- Produces: `RepositoryState` enum: `Clean`, `Dirty`, `NoCommits`, `DetachedHead`, `Unknown`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Domain.Tests/RepositoryInfoTests.cs`:
```csharp
[Fact]
public void RepositoryInfo_StoresProperties()
{
    var info = new RepositoryInfo("/repo", "main", false, true);
    Assert.Equal("/repo", info.RootPath);
    Assert.Equal("main", info.Branch);
    Assert.False(info.IsDetachedHead);
    Assert.True(info.HasCommits);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Domain.Tests --filter "RepositoryInfo_StoresProperties"`
Expected: FAIL (type not found).

- [ ] **Step 3: Implement domain entities and interfaces**

Implement `RepositoryInfo` as a record with positional constructor. Implement `RepositoryStatus` similarly. Implement `RepositoryState` enum. Implement `IGitRepositoryDetector` and `IGitRepository` interfaces with the signatures above.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Domain.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Domain tests/GitMind.Domain.Tests
git commit -m "feat(domain): add core repository contracts and entities"
```

---

## Task 3: Shared Layer — Result Pattern

**Files:**
- Create: `src/GitMind.Shared/Results/Result.cs`
- Create: `src/GitMind.Shared/Results/Result{T}.cs`
- Create: `src/GitMind.Shared/Extensions/StringExtensions.cs`

**Interfaces:**
- Produces: `Result` (non-generic) with `IsSuccess` (bool), `Error` (string?), `static Success()`, `static Failure(string error)`.
- Produces: `Result<T>` with `IsSuccess` (bool), `Value` (T), `Error` (string?), `static Success(T value)`, `static Failure(string error)`.
- Produces: `StringExtensions.Truncate(this string value, int maxLength)` → string.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Shared.Tests/ResultTests.cs` (add test project if not exists):
```csharp
[Fact]
public void Result_Success_HasNoError()
{
    var result = Result.Success();
    Assert.True(result.IsSuccess);
    Assert.Null(result.Error);
}

[Fact]
public void Result_Failure_HasError()
{
    var result = Result.Failure("boom");
    Assert.False(result.IsSuccess);
    Assert.Equal("boom", result.Error);
}

[Fact]
public void ResultT_Success_StoresValue()
{
    var result = Result<int>.Success(42);
    Assert.True(result.IsSuccess);
    Assert.Equal(42, result.Value);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Shared.Tests --filter "Result"`
Expected: FAIL.

- [ ] **Step 3: Implement Result pattern**

Implement `Result` and `Result<T>` with the signatures above. Implement `StringExtensions.Truncate`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Shared.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Shared tests/GitMind.Shared.Tests
git commit -m "feat(shared): add Result pattern and string extensions"
```

---

## Task 4: Infrastructure — Git Repository Detector

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitProcessRunner.cs`
- Create: `src/GitMind.Infrastructure/Git/GitRepositoryDetector.cs`
- Create: `src/GitMind.Infrastructure/Git/GitRepository.cs`

**Interfaces:**
- Consumes: `IGitRepositoryDetector`, `IGitRepository`, `RepositoryInfo`, `RepositoryStatus` from Domain.
- Produces: `GitProcessRunner.RunAsync(string args, string workingDir, CancellationToken ct)` → `Task<(int ExitCode, string StdOut, string StdErr)>`.
- Produces: `GitRepositoryDetector.DetectAsync(string path, CancellationToken ct)` → `Task<RepositoryInfo?>`.
- Produces: `GitRepository` implementing `IGitRepository` with constructor `(string rootPath, GitProcessRunner runner)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitRepositoryDetectorTests.cs`:
```csharp
[Fact]
public async Task DetectAsync_InGitRepo_ReturnsInfo()
{
    var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    Directory.CreateDirectory(dir);
    await RunGitAsync(dir, "init");
    await RunGitAsync(dir, "config user.email test@test.com");
    await RunGitAsync(dir, "config user.name Test");

    var detector = new GitRepositoryDetector(new GitProcessRunner());
    var info = await detector.DetectAsync(dir, CancellationToken.None);

    Assert.NotNull(info);
    Assert.Equal(dir, info.RootPath, StringComparer.OrdinalIgnoreCase);
    Assert.False(info.HasCommits);
}

[Fact]
public async Task DetectAsync_NotInGitRepo_ReturnsNull()
{
    var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    Directory.CreateDirectory(dir);

    var detector = new GitRepositoryDetector(new GitProcessRunner());
    var info = await detector.DetectAsync(dir, CancellationToken.None);

    Assert.Null(info);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "DetectAsync"`
Expected: FAIL.

- [ ] **Step 3: Implement Git process runner and detector**

`GitProcessRunner.RunAsync`: use `Process.Start` with `RedirectStandardOutput`, `RedirectStandardError`, `UseShellExecute = false`. Catch `Win32Exception` (git not found) and return `(-1, "", "git not found on PATH")`.

`GitRepositoryDetector.DetectAsync`:
1. Run `git rev-parse --is-inside-work-tree` in `path`. If exit code != 0, return null.
2. Run `git rev-parse --show-toplevel` to get root.
3. Run `git symbolic-ref --short HEAD`. If fails (detached), run `git rev-parse --short HEAD`.
4. Run `git rev-list --count HEAD`. If exit code != 0, `HasCommits = false`.
5. Return `RepositoryInfo(root, branch, isDetached, hasCommits)`.

`GitRepository.GetStatusAsync`:
1. Run `git status --porcelain`.
2. Parse: lines starting with `??` = untracked, ` M`/`MM` = modified, `M `/`A ` = staged, ` D`/`D ` = deleted.
3. Return `RepositoryStatus`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure tests/GitMind.Infrastructure.Tests
git commit -m "feat(infra): add Git repository detector and status reader"
```

---

## Task 5: Application Layer — Repository Service

**Files:**
- Create: `src/GitMind.Application/Abstractions/IRepositoryService.cs`
- Create: `src/GitMind.Application/Services/RepositoryService.cs`
- Create: `src/GitMind.Application/DTOs/RepositoryDto.cs`

**Interfaces:**
- Consumes: `IGitRepositoryDetector`, `IGitRepository` from Domain; `Result<T>` from Shared.
- Produces: `IRepositoryService` with `Task<Result<RepositoryDto>> GetCurrentRepositoryAsync(string? path, CancellationToken ct)`.
- Produces: `RepositoryDto` with `RootPath` (string), `Branch` (string), `State` (RepositoryState), `StagedCount` (int), `ModifiedCount` (int), `UntrackedCount` (int).

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Application.Tests/RepositoryServiceTests.cs`:
```csharp
[Fact]
public async Task GetCurrentRepositoryAsync_NotInRepo_ReturnsFailure()
{
    var detector = new Mock<IGitRepositoryDetector>();
    detector.Setup(d => d.DetectAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RepositoryInfo?)null);
    var service = new RepositoryService(detector.Object);
    var result = await service.GetCurrentRepositoryAsync("/not-a-repo", CancellationToken.None);
    Assert.False(result.IsSuccess);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Application.Tests --filter "GetCurrentRepositoryAsync_NotInRepo"`
Expected: FAIL.

- [ ] **Step 3: Implement RepositoryService**

`GetCurrentRepositoryAsync`:
1. Call `detector.DetectAsync(path ?? Directory.GetCurrentDirectory(), ct)`.
2. If null, return `Result<RepositoryDto>.Failure("Not a Git repository.")`.
3. Create `GitRepository` from detected info (or accept via factory).
4. Call `GetStatusAsync`.
5. Map to `RepositoryDto` with `State` derived: `IsClean && counts == 0` → `Clean`, else → `Dirty`; `!HasCommits` → `NoCommits`; `IsDetachedHead` → `DetachedHead`.
6. Return `Result<RepositoryDto>.Success(dto)`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Application.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Application tests/GitMind.Application.Tests
git commit -m "feat(application): add repository service with status aggregation"
```

---

## Task 6: CLI — Entry Point and Dependency Injection

**Files:**
- Create: `src/GitMind.CLI/Program.cs`
- Create: `src/GitMind.CLI/DependencyInjection/ServiceRegistration.cs`

**Interfaces:**
- Consumes: All layers via DI.
- Produces: `Program.Main(string[] args)` → `Task<int>`.
- Produces: `ServiceRegistration.AddGitMindServices(this IServiceCollection)`.

- [ ] **Step 1: Implement Program.cs and DI**

`Program.cs`:
```csharp
public static async Task<int> Main(string[] args)
{
    var services = new ServiceCollection();
    services.AddGitMindServices();
    services.AddLogging(b => b.AddConsole());
    var provider = services.BuildServiceProvider();

    var rootCommand = new RootCommand("GitMind CLI — AI-Powered Git Workflow Automation");
    // subcommands registered in Task 7, 8
    return await rootCommand.InvokeAsync(args);
}
```

`ServiceRegistration.AddGitMindServices`:
- Register `GitProcessRunner` as singleton.
- Register `IGitRepositoryDetector` → `GitRepositoryDetector` (transient).
- Register `IRepositoryService` → `RepositoryService` (transient).

- [ ] **Step 2: Build and run to verify**

Run: `dotnet run --project src/GitMind.CLI -- --help`
Expected: Prints help (no subcommands yet, just root).

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add entry point with DI and logging"
```

---

## Task 7: CLI — Status Command

**Files:**
- Create: `src/GitMind.CLI/Commands/StatusCommand.cs`
- Create: `src/GitMind.CLI/Commands/RootCommandFactory.cs` (or modify Program.cs)

**Interfaces:**
- Consumes: `IRepositoryService` from Application; Spectre.Console for output.
- Produces: `StatusCommand` (System.CommandLine `Command`) with handler that calls `IRepositoryService.GetCurrentRepositoryAsync` and prints result.

- [ ] **Step 1: Implement StatusCommand**

`StatusCommand`:
- Name: `status`
- Description: "Show the status of the current Git repository"
- Handler: resolve `IRepositoryService` from DI service provider (passed via closure or command handler context), call `GetCurrentRepositoryAsync`, print:
  - If failure: red error message via `AnsiConsole.MarkupLine("[red]...[/]")`.
  - If success: use Spectre.Console `Table` with columns: Property, Value. Rows: Branch, State, Staged, Modified, Untracked.

Register in root command.

- [ ] **Step 2: Build and test manually**

Run: `cd <any-git-repo> && dotnet run --project <path>/src/GitMind.CLI -- status`
Expected: Prints branch name and file counts in a table.

Run: `cd <non-git-dir> && dotnet run --project <path>/src/GitMind.CLI -- status`
Expected: Prints "Not a Git repository." in red.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI/Commands
git commit -m "feat(cli): add status command with Spectre.Console output"
```

---

## Task 8: CLI — Init Command

**Files:**
- Create: `src/GitMind.CLI/Commands/InitCommand.cs`

**Interfaces:**
- Consumes: `IGitRepositoryDetector` from Domain.
- Produces: `InitCommand` with handler that creates `.gitmind/config.json`.

- [ ] **Step 1: Implement InitCommand**

`InitCommand`:
- Name: `init`
- Description: "Initialize GitMind configuration for the current repository"
- Handler:
  1. Detect if current dir is a git repo (use `IGitRepositoryDetector`). If not, print warning: "Not a Git repository. Config will be created in current directory."
  2. Create `.gitmind/` directory.
  3. Write default `config.json` with Gemini as first provider:
     ```json
     {
       "ai": { "provider": "gemini", "language": "fr" },
       "commit": { "convention": "conventional", "max_length": 100 },
       "workflow": { "mode": "hybrid", "auto_push": false, "confirm_commit": true, "confirm_push": true },
       "security": { "detect_secrets": true, "protect_force_push": true }
     }
     ```
  4. Print success: "GitMind initialized. Config written to .gitmind/config.json"

Register in root command.

- [ ] **Step 2: Build and test manually**

Run: `cd <temp-dir> && dotnet run --project <path>/src/GitMind.CLI -- init`
Expected: Creates `.gitmind/config.json` and prints success.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI/Commands/InitCommand.cs
git commit -m "feat(cli): add init command with default config (Gemini first)"
```

---

## Task 9: Version Output

**Files:**
- Modify: `src/GitMind.CLI/Program.cs`

**Interfaces:**
- Produces: `--version` option showing `1.0.0`.

- [ ] **Step 1: Add version option**

Use `RootCommand` with `SetHandler` or add a `--version` option. Alternatively, rely on System.CommandLine's built-in version handling via `rootCommand.Description` and assembly info. Set `<Version>1.0.0</Version>` in `Directory.Build.props` (already done in Task 1).

Implement a `--version` flag that prints `GitMind CLI 1.0.0`.

- [ ] **Step 2: Verify**

Run: `dotnet run --project src/GitMind.CLI -- --version`
Expected: `1.0.0` or `GitMind CLI 1.0.0`.

Run: `dotnet run --project src/GitMind.CLI -- --help`
Expected: Lists `status`, `init` commands and `--version` option.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add version output"
```

---

## Task 10: Integration Tests

**Files:**
- Create: `tests/GitMind.Integration.Tests/GitMind.Integration.Tests.csproj`
- Create: `tests/GitMind.Integration.Tests/StatusCommandTests.cs`

**Interfaces:**
- Consumes: CLI commands via `RootCommand.InvokeAsync` with a temp directory.

- [ ] **Step 1: Write integration test**

```csharp
[Fact]
public async Task Status_InGitRepo_ExitsZero()
{
    var dir = CreateTempGitRepo(); // helper: create temp dir, git init, config
    var originalDir = Directory.GetCurrentDirectory();
    Directory.SetCurrentDirectory(dir);
    try
    {
        var rootCommand = BuildRootCommand(); // from Program or test helper
        var exitCode = await rootCommand.InvokeAsync("status");
        Assert.Equal(0, exitCode);
    }
    finally
    {
        Directory.SetCurrentDirectory(originalDir);
    }
}

[Fact]
public async Task Status_NotInGitRepo_ExitsNonZero()
{
    var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    Directory.CreateDirectory(dir);
    var originalDir = Directory.GetCurrentDirectory();
    Directory.SetCurrentDirectory(dir);
    try
    {
        var rootCommand = BuildRootCommand();
        var exitCode = await rootCommand.InvokeAsync("status");
        Assert.NotEqual(0, exitCode);
    }
    finally
    {
        Directory.SetCurrentDirectory(originalDir);
    }
}
```

- [ ] **Step 2: Run integration tests**

Run: `dotnet test tests/GitMind.Integration.Tests`
Expected: PASS.

- [ ] **Step 3: Run all tests**

Run: `dotnet test GitMind.sln`
Expected: All tests pass.

- [ ] **Step 4: Commit**

```bash
git add tests/GitMind.Integration.Tests
git commit -m "test: add integration tests for CLI commands"
```

---

## Self-Review Checklist

- [ ] Every spec requirement for Phase 1 has a corresponding task (solution structure, CLI, repo detection, status, init, version, help, tests).
- [ ] No task depends on a later task's output.
- [ ] All interfaces referenced in later tasks are defined in earlier tasks' "Produces" blocks.
- [ ] Review Focus items 1-5 each have a test:
  1. Outside Git repo → Task 7 (StatusCommand prints error) + Task 10 (integration test).
  2. Git not installed → Task 4 (GitProcessRunner catches Win32Exception).
  3. Empty repo → Task 4 (DetectAsync handles no-commits case).
  4. Detached HEAD → Task 4 (branch detection falls back to commit hash).
  5. Init in non-git dir → Task 8 (InitCommand warns but proceeds).
- [ ] Plan length is proportional to spec Phase 1 scope.

---

## Execution Handoff

Plan complete and saved to `docs/superpowers/plans/2026-12-30-phase1-fondations.md`. Please review the plan. Does it capture what you want?

Which execution approach would you prefer?

- **Subagent-driven** — A fresh subagent implements each task and a fresh reviewer checks it before the next one starts, then a whole-branch review at the end. Most thorough; costs a fresh context per task and per review.
- **Native** — I implement every task myself in this session, then one fresh reviewer checks the whole branch. Cheapest and fastest.

For this plan I recommend **Native**, because the tasks are tightly coupled through shared interfaces (Domain → Application → Infrastructure → CLI) and a single implementer maintaining context across all layers will be faster and more consistent. Does the plan capture what you want, and which approach should we use?