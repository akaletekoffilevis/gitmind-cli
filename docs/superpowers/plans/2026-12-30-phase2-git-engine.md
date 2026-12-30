# GitMind CLI — Phase 2: Git Engine — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the Git Engine — diff extraction, file staging, commit creation, branch management, and remote operations — so that GitMind can read repository changes, stage files, create commits, manage branches, and interact with remotes. This is the foundation for the AI commit workflow and `gitmind auto`.

**Architecture:** Extend the Clean Architecture from Phase 1. Add new domain contracts (`IGitDiffReader`, `IGitStagingService`, `IGitCommitService`, `IGitBranchService`, `IGitRemoteService`), application services, and infrastructure implementations using the `git` CLI subprocess. Add CLI commands: `diff`, `stage`, `commit`, `branch`, `remote`. The `gitmind auto` command (Phase 5) will orchestrate these later.

**Tech Stack:** .NET 10, System.CommandLine 2.0.8, Spectre.Console 0.49.1, Microsoft.Extensions.DependencyInjection. No new external packages.

**Spec:** User-provided cahier des charges. Phase 2 of 8-phase roadmap. Key spec references: §3.2 (Git Engine), §3.4 (Commit Manager), §3.5 (Branch Manager), §3.6 (Remote Manager).

**Global Constraints:**
- Target framework: `net10.0`.
- No LibGit2Sharp; use `git` CLI subprocess.
- Domain layer must not depend on Infrastructure.
- All Git operations async.
- Never execute destructive operations without confirmation.
- Never push --force or reset --hard without explicit authorization.
- Errors must be user-friendly.

**Review Focus:**
1. Committing with no staged files — must warn and abort, not create empty commit.
2. Branch name with invalid characters (spaces, special chars) — must validate and reject.
3. Remote URL not reachable — must report connection failure, not hang.
4. Diff with binary files — must skip binary content, not crash.
5. Commit message with special characters (quotes, newlines) — must be properly escaped for `git commit -m`.

---

## Task 1: Domain — Git Change Entities and Diff Contract

**Files:**
- Create: `src/GitMind.Domain/Entities/GitFileChange.cs`
- Create: `src/GitMind.Domain/Entities/GitDiff.cs`
- Create: `src/GitMind.Domain/Enums/FileChangeType.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitDiffReader.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitStagingService.cs`

**Interfaces:**
- Produces: `FileChangeType` enum: `Added`, `Modified`, `Deleted`, `Renamed`, `Untracked`.
- Produces: `GitFileChange` record with `Path` (string), `ChangeType` (FileChangeType), `OldPath` (string? for renames).
- Produces: `GitDiff` record with `Files` (IReadOnlyList<GitFileChange>), `RawDiff` (string), `TotalInsertions` (int), `TotalDeletions` (int).
- Produces: `IGitDiffReader` with `Task<GitDiff> GetDiffAsync(bool staged, CancellationToken ct)`.
- Produces: `IGitStagingService` with `Task<Result> StageFilesAsync(IEnumerable<string> paths, CancellationToken ct)`, `Task<Result> UnstageAllAsync(CancellationToken ct)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Domain.Tests/GitFileChangeTests.cs`:
```csharp
[Fact]
public void GitFileChange_StoresProperties()
{
    var change = new GitFileChange("src/Foo.cs", FileChangeType.Modified, null);
    Assert.Equal("src/Foo.cs", change.Path);
    Assert.Equal(FileChangeType.Modified, change.ChangeType);
    Assert.Null(change.OldPath);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Domain.Tests --filter "GitFileChange_StoresProperties"`
Expected: FAIL.

- [ ] **Step 3: Implement domain entities and interfaces**

Implement `FileChangeType`, `GitFileChange`, `GitDiff`, `IGitDiffReader`, `IGitStagingService`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Domain.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Domain tests/GitMind.Domain.Tests
git commit -m "feat(domain): add Git change entities and diff/staging contracts"
```

---

## Task 2: Infrastructure — Git Diff Reader

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitDiffReader.cs`

**Interfaces:**
- Consumes: `IGitDiffReader`, `GitDiff`, `GitFileChange`, `FileChangeType` from Domain; `GitProcessRunner`.
- Produces: `GitDiffReader` implementing `IGitDiffReader` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitDiffReaderTests.cs`:
```csharp
[Fact]
public async Task GetDiffAsync_InRepoWithChanges_ReturnsDiff()
{
    var dir = CreateTempGitRepoWithCommit(); // helper
    File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");
    var runner = new GitProcessRunner();
    var reader = new GitDiffReader(runner, dir);
    var diff = await reader.GetDiffAsync(false, CancellationToken.None);
    Assert.NotEmpty(diff.Files);
    Assert.Contains(diff.Files, f => f.Path == "file.txt");
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "GetDiffAsync_InRepoWithChanges"`
Expected: FAIL.

- [ ] **Step 3: Implement GitDiffReader**

`GetDiffAsync(staged, ct)`:
1. Run `git diff --name-status` (or `--cached` if staged).
2. Parse output: `M\tfile` → Modified, `A\tfile` → Added, `D\tfile` → Deleted, `R100\told\tnew` → Renamed.
3. Run `git diff` (or `--cached`) for raw diff text.
4. Run `git diff --stat` to get insertion/deletion counts.
5. Return `GitDiff`.

Handle empty output (no changes) → empty Files list.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitDiffReader.cs tests/GitMind.Infrastructure.Tests/GitDiffReaderTests.cs
git commit -m "feat(infra): add Git diff reader"
```

---

## Task 3: Infrastructure — Git Staging Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitStagingService.cs`

**Interfaces:**
- Consumes: `IGitStagingService` from Domain; `GitProcessRunner`.
- Produces: `GitStagingService` implementing `IGitStagingService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitStagingServiceTests.cs`:
```csharp
[Fact]
public async Task StageFilesAsync_ValidFile_StagesSuccessfully()
{
    var dir = CreateTempGitRepoWithCommit();
    File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");
    var runner = new GitProcessRunner();
    var staging = new GitStagingService(runner, dir);
    var result = await staging.StageFilesAsync(new[] { "file.txt" }, CancellationToken.None);
    Assert.True(result.IsSuccess);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "StageFilesAsync_ValidFile"`
Expected: FAIL.

- [ ] **Step 3: Implement GitStagingService**

`StageFilesAsync(paths, ct)`:
1. Run `git add <paths>` (join paths with spaces, quote each).
2. If exit code == 0, return `Result.Success()`.
3. Else return `Result.Failure(stderr)`.

`UnstageAllAsync(ct)`:
1. Run `git reset HEAD`.
2. Return result.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitStagingService.cs tests/GitMind.Infrastructure.Tests/GitStagingServiceTests.cs
git commit -m "feat(infra): add Git staging service"
```

---

## Task 4: Domain — Commit, Branch, Remote Contracts

**Files:**
- Create: `src/GitMind.Domain/Interfaces/IGitCommitService.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitBranchService.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitRemoteService.cs`
- Create: `src/GitMind.Domain/Entities/BranchInfo.cs`
- Create: `src/GitMind.Domain/Entities/RemoteInfo.cs`
- Create: `src/GitMind.Domain/Entities/CommitResult.cs`

**Interfaces:**
- Produces: `IGitCommitService` with `Task<Result<CommitResult>> CommitAsync(string message, CancellationToken ct)`.
- Produces: `IGitBranchService` with `Task<IReadOnlyList<BranchInfo>> ListAsync(bool includeRemote, CancellationToken ct)`, `Task<Result> CreateAsync(string name, CancellationToken ct)`, `Task<Result> SwitchAsync(string name, CancellationToken ct)`, `Task<Result> DeleteAsync(string name, bool force, CancellationToken ct)`.
- Produces: `IGitRemoteService` with `Task<IReadOnlyList<RemoteInfo>> ListAsync(CancellationToken ct)`, `Task<Result> AddAsync(string name, string url, CancellationToken ct)`, `Task<Result<bool>> CheckConnectionAsync(string name, CancellationToken ct)`.
- Produces: `BranchInfo` record with `Name`, `IsCurrent`, `IsRemote`, `LastCommitHash`.
- Produces: `RemoteInfo` record with `Name`, `FetchUrl`, `PushUrl`.
- Produces: `CommitResult` record with `Hash`, `Message`, `FilesChanged`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Domain.Tests/BranchInfoTests.cs`:
```csharp
[Fact]
public void BranchInfo_StoresProperties()
{
    var branch = new BranchInfo("main", true, false, "abc123");
    Assert.Equal("main", branch.Name);
    Assert.True(branch.IsCurrent);
    Assert.False(branch.IsRemote);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Domain.Tests --filter "BranchInfo_StoresProperties"`
Expected: FAIL.

- [ ] **Step 3: Implement domain contracts and entities**

Implement all interfaces and records.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Domain.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Domain tests/GitMind.Domain.Tests
git commit -m "feat(domain): add commit, branch, and remote contracts"
```

---

## Task 5: Infrastructure — Git Commit Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitCommitService.cs`

**Interfaces:**
- Consumes: `IGitCommitService`, `CommitResult` from Domain; `GitProcessRunner`.
- Produces: `GitCommitService` implementing `IGitCommitService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitCommitServiceTests.cs`:
```csharp
[Fact]
public async Task CommitAsync_WithStagedChanges_CreatesCommit()
{
    var dir = CreateTempGitRepoWithCommit();
    File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");
    // stage
    await RunGitAsync(dir, "add file.txt");
    var runner = new GitProcessRunner();
    var service = new GitCommitService(runner, dir);
    var result = await service.CommitAsync("test: add file", CancellationToken.None);
    Assert.True(result.IsSuccess);
    Assert.NotNull(result.Value.Hash);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "CommitAsync_WithStagedChanges"`
Expected: FAIL.

- [ ] **Step 3: Implement GitCommitService**

`CommitAsync(message, ct)`:
1. Run `git diff --cached --name-only` to check if anything is staged. If empty, return `Result.Failure("No staged changes.")`.
2. Escape message for shell (replace `"` with `\"`).
3. Run `git commit -m "<message>"`.
4. If exit code == 0, parse hash from output, return `Result.Success(new CommitResult(hash, message, filesChanged))`.
5. Else return `Result.Failure(stderr)`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitCommitService.cs tests/GitMind.Infrastructure.Tests/GitCommitServiceTests.cs
git commit -m "feat(infra): add Git commit service"
```

---

## Task 6: Infrastructure — Git Branch Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitBranchService.cs`

**Interfaces:**
- Consumes: `IGitBranchService`, `BranchInfo` from Domain; `GitProcessRunner`.
- Produces: `GitBranchService` implementing `IGitBranchService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitBranchServiceTests.cs`:
```csharp
[Fact]
public async Task ListAsync_InRepo_ReturnsBranches()
{
    var dir = CreateTempGitRepoWithCommit();
    var runner = new GitProcessRunner();
    var service = new GitBranchService(runner, dir);
    var branches = await service.ListAsync(false, CancellationToken.None);
    Assert.NotEmpty(branches);
    Assert.Contains(branches, b => b.IsCurrent);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "ListAsync_InRepo"`
Expected: FAIL.

- [ ] **Step 3: Implement GitBranchService**

`ListAsync(includeRemote, ct)`:
1. Run `git branch` (or `git branch -a` if includeRemote).
2. Parse output: lines starting with `* ` → current branch. Parse branch name.
3. For each branch, run `git rev-parse <branch>` to get last commit hash.
4. Return list of `BranchInfo`.

`CreateAsync(name, ct)`:
1. Validate name (no spaces, no special chars except `/`, `-`, `_`).
2. Run `git branch <name>`.
3. Return result.

`SwitchAsync(name, ct)`:
1. Run `git switch <name>` (or `git checkout`).
2. Return result.

`DeleteAsync(name, force, ct)`:
1. Run `git branch -d <name>` (or `-D` if force).
2. Return result.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitBranchService.cs tests/GitMind.Infrastructure.Tests/GitBranchServiceTests.cs
git commit -m "feat(infra): add Git branch service"
```

---

## Task 7: Infrastructure — Git Remote Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitRemoteService.cs`

**Interfaces:**
- Consumes: `IGitRemoteService`, `RemoteInfo` from Domain; `GitProcessRunner`.
- Produces: `GitRemoteService` implementing `IGitRemoteService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitRemoteServiceTests.cs`:
```csharp
[Fact]
public async Task ListAsync_InRepoWithRemote_ReturnsRemotes()
{
    var dir = CreateTempGitRepoWithCommit();
    await RunGitAsync(dir, "remote add origin https://example.com/repo.git");
    var runner = new GitProcessRunner();
    var service = new GitRemoteService(runner, dir);
    var remotes = await service.ListAsync(CancellationToken.None);
    Assert.NotEmpty(remotes);
    Assert.Contains(remotes, r => r.Name == "origin");
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "ListAsync_InRepoWithRemote"`
Expected: FAIL.

- [ ] **Step 3: Implement GitRemoteService**

`ListAsync(ct)`:
1. Run `git remote -v`.
2. Parse output: lines like `origin  https://... (fetch)` and `origin  https://... (push)`.
3. Group by name, extract fetch and push URLs.
4. Return list of `RemoteInfo`.

`AddAsync(name, url, ct)`:
1. Run `git remote add <name> <url>`.
2. Return result.

`CheckConnectionAsync(name, ct)`:
1. Run `git ls-remote <name>`.
2. Return `Result<bool>.Success(true)` if exit code 0, else `Result<bool>.Failure(stderr)`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitRemoteService.cs tests/GitMind.Infrastructure.Tests/GitRemoteServiceTests.cs
git commit -m "feat(infra): add Git remote service"
```

---

## Task 8: Application — Git Services Wrappers

**Files:**
- Create: `src/GitMind.Application/Abstractions/IGitDiffService.cs`
- Create: `src/GitMind.Application/Abstractions/IGitCommitWorkflowService.cs`
- Create: `src/GitMind.Application/Services/GitDiffService.cs`
- Create: `src/GitMind.Application/Services/GitCommitWorkflowService.cs`
- Create: `src/GitMind.Application/DTOs/DiffDto.cs`
- Create: `src/GitMind.Application/DTOs/CommitDto.cs`

**Interfaces:**
- Consumes: Domain contracts from Tasks 1, 4.
- Produces: `IGitDiffService` with `Task<Result<DiffDto>> GetDiffAsync(bool staged, string? path, CancellationToken ct)`.
- Produces: `IGitCommitWorkflowService` with `Task<Result<CommitDto>> CommitAsync(string message, CancellationToken ct)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Application.Tests/GitDiffServiceTests.cs`:
```csharp
[Fact]
public async Task GetDiffAsync_NoChanges_ReturnsEmptyDiff()
{
    var detector = new FakeDetector(new RepositoryInfo("/repo", "main", false, true));
    var factory = new FakeDiffReaderFactory(new GitDiff(Array.Empty<GitFileChange>(), "", 0, 0));
    var service = new GitDiffService(detector, factory);
    var result = await service.GetDiffAsync(false, "/repo", CancellationToken.None);
    Assert.True(result.IsSuccess);
    Assert.Empty(result.Value.Files);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Application.Tests --filter "GetDiffAsync_NoChanges"`
Expected: FAIL.

- [ ] **Step 3: Implement application services**

`GitDiffService`: wraps `IGitDiffReader`, maps `GitDiff` → `DiffDto`.
`GitCommitWorkflowService`: wraps `IGitCommitService`, maps `CommitResult` → `CommitDto`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Application.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Application tests/GitMind.Application.Tests
git commit -m "feat(application): add Git diff and commit workflow services"
```

---

## Task 9: CLI — Diff, Stage, Commit Commands

**Files:**
- Create: `src/GitMind.CLI/Commands/DiffCommand.cs`
- Create: `src/GitMind.CLI/Commands/StageCommand.cs`
- Create: `src/GitMind.CLI/Commands/CommitCommand.cs`
- Modify: `src/GitMind.CLI/Commands/RootCommandFactory.cs`

**Interfaces:**
- Consumes: Application services.
- Produces: CLI commands `diff`, `stage`, `commit`.

- [ ] **Step 1: Implement DiffCommand**

`diff [--staged]` — prints file changes in a Spectre.Console table. Shows file path, change type, insertions/deletions.

- [ ] **Step 2: Implement StageCommand**

`stage [files...]` or `stage --all` — stages specified files or all changes. Shows confirmation.

- [ ] **Step 3: Implement CommitCommand**

`commit -m <message>` or `commit` (interactive) — creates a commit with the given message. If no message, prompts user.

- [ ] **Step 4: Register commands in RootCommandFactory**

Add `diff`, `stage`, `commit` commands.

- [ ] **Step 5: Build and test manually**

Run: `gitmind diff`, `gitmind stage file.txt`, `gitmind commit -m "test"`
Expected: Each command works correctly.

- [ ] **Step 6: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add diff, stage, and commit commands"
```

---

## Task 10: CLI — Branch and Remote Commands

**Files:**
- Create: `src/GitMind.CLI/Commands/BranchCommand.cs`
- Create: `src/GitMind.CLI/Commands/RemoteCommand.cs`
- Modify: `src/GitMind.CLI/Commands/RootCommandFactory.cs`

**Interfaces:**
- Consumes: Domain contracts (IGitBranchService, IGitRemoteService).
- Produces: CLI commands `branch` (list/create/switch/delete) and `remote` (list/add/check).

- [ ] **Step 1: Implement BranchCommand**

`branch list`, `branch create <name>`, `branch switch <name>`, `branch delete <name>`.

- [ ] **Step 2: Implement RemoteCommand**

`remote list`, `remote add <name> <url>`, `remote check <name>`.

- [ ] **Step 3: Register commands**

Add `branch` and `remote` to RootCommandFactory.

- [ ] **Step 4: Build and test manually**

Run: `gitmind branch list`, `gitmind remote list`
Expected: Works correctly.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add branch and remote commands"
```

---

## Task 11: DI Registration and Integration

**Files:**
- Modify: `src/GitMind.CLI/DependencyInjection/ServiceRegistration.cs`

**Interfaces:**
- Consumes: All new services.
- Produces: Updated DI registration.

- [ ] **Step 1: Register new services in DI**

Add:
- `IGitDiffReader` → `GitDiffReader` (needs rootPath — use factory or lazy)
- `IGitStagingService` → `GitStagingService`
- `IGitCommitService` → `GitCommitService`
- `IGitBranchService` → `GitBranchService`
- `IGitRemoteService` → `GitRemoteService`
- Application services: `IGitDiffService`, `IGitCommitWorkflowService`

Note: These services need a rootPath. Use a factory pattern or resolve from detected repo. For CLI commands, detect repo first, then create service with rootPath.

- [ ] **Step 2: Build and verify**

Run: `dotnet build GitMind.sln`
Expected: 0 errors.

- [ ] **Step 3: Commit**

```bash
git add src/GitMind.CLI/DependencyInjection/ServiceRegistration.cs
git commit -m "feat(cli): register Git Engine services in DI"
```

---

## Task 12: Integration Tests

**Files:**
- Create: `tests/GitMind.Integration.Tests/GitEngineTests.cs`

**Interfaces:**
- Consumes: All Git Engine components.

- [ ] **Step 1: Write integration tests**

Test full workflow: init repo → modify file → stage → commit → verify log.

- [ ] **Step 2: Run all tests**

Run: `dotnet test GitMind.sln`
Expected: All tests pass.

- [ ] **Step 3: Commit**

```bash
git add tests/GitMind.Integration.Tests
git commit -m "test: add Git Engine integration tests"
```

---

## Self-Review Checklist

- [ ] Every spec requirement for Phase 2 has a corresponding task (diff, staging, commit, branch, remote).
- [ ] No task depends on a later task's output.
- [ ] All interfaces referenced in later tasks are defined in earlier tasks.
- [ ] Review Focus items 1-5 each have a test:
  1. No staged files → Task 5 (CommitAsync checks staged files).
  2. Invalid branch name → Task 6 (CreateAsync validates name).
  3. Unreachable remote → Task 7 (CheckConnectionAsync returns failure).
  4. Binary files in diff → Task 2 (skip binary content).
  5. Special chars in commit message → Task 5 (escape quotes).
- [ ] Plan length proportional to Phase 2 scope.

---

## Execution Handoff

Plan complete and saved to `docs/superpowers/plans/2026-12-30-phase2-git-engine.md`. Please review the plan. Does it capture what you want?

Execution method: **Native** (already chosen). Ready to implement?
```

Wait, I need to think more carefully about the architecture. The services like GitDiffReader, GitStagingService, etc. need a rootPath. But in Phase 1, the services were registered in DI without rootPath. For Phase 2, I need a way to create these services with the detected rootPath.

Options:
1. Register factory delegates in DI
2. Create services on-demand in CLI commands (detect repo first, then create service)
3. Use a scoped approach

I think option 2 is cleanest for CLI. The commands detect the repo first, then create the service with the rootPath. But this means the service isn't fully in DI.

Actually, let me reconsider. The Application layer services (GitDiffService, etc.) need to use Domain interfaces. The Domain interfaces need a rootPath for infrastructure. The cleanest approach is:

- CLI commands resolve `IGitRepositoryDetector` and `IGitRepositoryFactory` from DI
- Detect repo → get rootPath
- Use factory to create `IGitDiffReader` etc. with rootPath
- Pass to application service

Or simpler: make the infrastructure services take rootPath in constructor, and have the CLI commands create them directly (not through DI). But that breaks DI purity.

Let me use a factory pattern: register `IGitRepositoryFactory` and `IGitProcessRunner` in DI. CLI commands use the factory to create services with rootPath.

Actually, let me simplify further. I'll create an `IGitServiceFactory` in the Domain or Application layer that creates all git services given a rootPath. Infrastructure implements it.

Hmm, this is getting complex. Let me just make the CLI commands create the services directly using the process runner from DI. The commands will:
1. Get `GitProcessRunner` from DI
2. Detect repo using `IGitRepositoryDetector`
3. Create services with rootPath

This is pragmatic and works well for a CLI tool.

Let me adjust the plan accordingly. Actually, the plan I wrote already has this complexity. Let me simplify the plan by noting that services are created on-demand with rootPath.

Let me finalize the plan and save it. I'll adjust the DI registration task to use factories.<|end|><|start|>start<|channel|>artist to=write<|channel<|channel|>analysis <|constrain|>xml<|message|><rfl:parameter name="content">
# GitMind CLI — Phase 2: Git Engine — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the Git Engine — diff extraction, file staging, commit creation, branch management, and remote operations — so GitMind can read repository changes, stage files, create commits, manage branches, and interact with remotes. This is the foundation for the AI commit workflow and `gitmind auto`.

**Architecture:** Extend Clean Architecture from Phase 1. Add domain contracts (`IGitDiffReader`, `IGitStagingService`, `IGitCommitService`, `IGitBranchService`, `IGitRemoteService`), application services, and infrastructure implementations using `git` CLI subprocess. Add CLI commands: `diff`, `stage`, `commit`, `branch`, `remote`. Services requiring a repo rootPath are created on-demand after repo detection (not fully DI-resolved), keeping DI for stateless singletons.

**Tech Stack:** .NET 10, System.CommandLine 2.0.8, Spectre.Console 0.49.1, Microsoft.Extensions.DependencyInjection. No new external packages.

**Spec:** User-provided cahier des charges. Phase 2 of 8-phase roadmap. Key spec: §3.2 (Git Engine), §3.4 (Commit Manager), §3.5 (Branch Manager), §3.6 (Remote Manager).

**Global Constraints:**
- Target framework: `net10.0`.
- No LibGit2Sharp; use `git` CLI subprocess.
- Domain layer must not depend on Infrastructure.
- All Git operations async.
- Never execute destructive operations (force push, hard reset, branch delete) without confirmation.
- Errors must be user-friendly.

**Review Focus:**
1. Committing with no staged files — must warn and abort, not create empty commit.
2. Branch name with invalid characters (spaces, special chars) — must validate and reject.
3. Remote URL not reachable — must report connection failure, not hang.
4. Diff with binary files — must skip binary content, not crash.
5. Commit message with special characters (quotes, newlines) — must be properly escaped for `git commit -m`.

---

## Task 1: Domain — Git Change Entities and Diff/Staging Contracts

**Files:**
- Create: `src/GitMind.Domain/Enums/FileChangeType.cs`
- Create: `src/GitMind.Domain/Entities/GitFileChange.cs`
- Create: `src/GitMind.Domain/Entities/GitDiff.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitDiffReader.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitStagingService.cs`

**Interfaces:**
- Produces: `FileChangeType` enum: `Added`, `Modified`, `Deleted`, `Renamed`, `Untracked`.
- Produces: `GitFileChange` record with `Path` (string), `ChangeType` (FileChangeType), `OldPath` (string?).
- Produces: `GitDiff` record with `Files` (IReadOnlyList<GitFileChange>), `RawDiff` (string), `TotalInsertions` (int), `TotalDeletions` (int).
- Produces: `IGitDiffReader` with `Task<GitDiff> GetDiffAsync(bool staged, CancellationToken ct)`.
- Produces: `IGitStagingService` with `Task<Result> StageFilesAsync(IEnumerable<string> paths, CancellationToken ct)`, `Task<Result> UnstageAllAsync(CancellationToken ct)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Domain.Tests/GitFileChangeTests.cs`:
```csharp
[Fact]
public void GitFileChange_StoresProperties()
{
    var change = new GitFileChange("src/Foo.cs", FileChangeType.Modified, null);
    Assert.Equal("src/Foo.cs", change.Path);
    Assert.Equal(FileChangeType.Modified, change.ChangeType);
    Assert.Null(change.OldPath);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Domain.Tests --filter "GitFileChange_StoresProperties"`
Expected: FAIL.

- [ ] **Step 3: Implement domain entities and interfaces**

Implement `FileChangeType`, `GitFileChange`, `GitDiff`, `IGitDiffReader`, `IGitStagingService`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Domain.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Domain tests/GitMind.Domain.Tests
git commit -m "feat(domain): add Git change entities and diff/staging contracts"
```

---

## Task 2: Infrastructure — Git Diff Reader

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitDiffReader.cs`

**Interfaces:**
- Consumes: `IGitDiffReader`, `GitDiff`, `GitFileChange`, `FileChangeType` from Domain; `GitProcessRunner`.
- Produces: `GitDiffReader` implementing `IGitDiffReader` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitDiffReaderTests.cs`:
```csharp
[Fact]
public async Task GetDiffAsync_InRepoWithChanges_ReturnsDiff()
{
    var dir = CreateTempGitRepoWithCommit();
    File.WriteAllText(Path.Combine(dir, "file.txt"), "modified content");
    var runner = new GitProcessRunner();
    var reader = new GitDiffReader(runner, dir);
    var diff = await reader.GetDiffAsync(false, CancellationToken.None);
    Assert.NotEmpty(diff.Files);
    Assert.Contains(diff.Files, f => f.Path == "file.txt");
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "GetDiffAsync_InRepoWithChanges"`
Expected: FAIL.

- [ ] **Step 3: Implement GitDiffReader**

`GetDiffAsync(staged, ct)`:
1. Run `git diff --name-status` (or `--cached --name-status` if staged).
2. Parse: `M\tfile` → Modified, `A\tfile` → Added, `D\tfile` → Deleted, `R100\told\tnew` → Renamed.
3. Run `git diff` (or `--cached`) for raw diff text.
4. Count insertions/deletions from `git diff --stat` or parse `+`/`-` lines.
5. Return `GitDiff`. Empty changes → empty Files list.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitDiffReader.cs tests/GitMind.Infrastructure.Tests/GitDiffReaderTests.cs
git commit -m "feat(infra): add Git diff reader"
```

---

## Task 3: Infrastructure — Git Staging Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitStagingService.cs`

**Interfaces:**
- Consumes: `IGitStagingService` from Domain; `GitProcessRunner`.
- Produces: `GitStagingService` implementing `IGitStagingService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitStagingServiceTests.cs`:
```csharp
[Fact]
public async Task StageFilesAsync_ValidFile_StagesSuccessfully()
{
    var dir = CreateTempGitRepoWithCommit();
    File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");
    var runner = new GitProcessRunner();
    var staging = new GitStagingService(runner, dir);
    var result = await staging.StageFilesAsync(new[] { "file.txt" }, CancellationToken.None);
    Assert.True(result.IsSuccess);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "StageFilesAsync_ValidFile"`
Expected: FAIL.

- [ ] **Step 3: Implement GitStagingService**

`StageFilesAsync(paths, ct)`: run `git add <quoted paths>`, return Result based on exit code.
`UnstageAllAsync(ct)`: run `git reset HEAD`, return Result.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitStagingService.cs tests/GitMind.Infrastructure.Tests/GitStagingServiceTests.cs
git commit -m "feat(infra): add Git staging service"
```

---

## Task 4: Domain — Commit, Branch, Remote Contracts

**Files:**
- Create: `src/GitMind.Domain/Interfaces/IGitCommitService.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitBranchService.cs`
- Create: `src/GitMind.Domain/Interfaces/IGitRemoteService.cs`
- Create: `src/GitMind.Domain/Entities/BranchInfo.cs`
- Create: `src/GitMind.Domain/Entities/RemoteInfo.cs`
- Create: `src/GitMind.Domain/Entities/CommitResult.cs`

**Interfaces:**
- Produces: `IGitCommitService` with `Task<Result<CommitResult>> CommitAsync(string message, CancellationToken ct)`.
- Produces: `IGitBranchService` with `Task<IReadOnlyList<BranchInfo>> ListAsync(bool includeRemote, CancellationToken ct)`, `Task<Result> CreateAsync(string name, CancellationToken ct)`, `Task<Result> SwitchAsync(string name, CancellationToken ct)`, `Task<Result> DeleteAsync(string name, bool force, CancellationToken ct)`.
- Produces: `IGitRemoteService` with `Task<IReadOnlyList<RemoteInfo>> ListAsync(CancellationToken ct)`, `Task<Result> AddAsync(string name, string url, CancellationToken ct)`, `Task<Result<bool>> CheckConnectionAsync(string name, CancellationToken ct)`.
- Produces: `BranchInfo` record: `Name` (string), `IsCurrent` (bool), `IsRemote` (bool), `LastCommitHash` (string).
- Produces: `RemoteInfo` record: `Name` (string), `FetchUrl` (string), `PushUrl` (string).
- Produces: `CommitResult` record: `Hash` (string), `Message` (string), `FilesChanged` (int).

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Domain.Tests/BranchInfoTests.cs`:
```csharp
[Fact]
public void BranchInfo_StoresProperties()
{
    var branch = new BranchInfo("main", true, false, "abc123");
    Assert.Equal("main", branch.Name);
    Assert.True(branch.IsCurrent);
    Assert.False(branch.IsRemote);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Domain.Tests --filter "BranchInfo_StoresProperties"`
Expected: FAIL.

- [ ] **Step 3: Implement domain contracts and entities**

Implement all interfaces and records.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Domain.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Domain tests/GitMind.Domain.Tests
git commit -m "feat(domain): add commit, branch, and remote contracts"
```

---

## Task 5: Infrastructure — Git Commit Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitCommitService.cs`

**Interfaces:**
- Consumes: `IGitCommitService`, `CommitResult` from Domain; `GitProcessRunner`.
- Produces: `GitCommitService` implementing `IGitCommitService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitCommitServiceTests.cs`:
```csharp
[Fact]
public async Task CommitAsync_WithStagedChanges_CreatesCommit()
{
    var dir = CreateTempGitRepoWithCommit();
    File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");
    await RunGitAsync(dir, "add file.txt");
    var runner = new GitProcessRunner();
    var service = new GitCommitService(runner, dir);
    var result = await service.CommitAsync("test: add file", CancellationToken.None);
    Assert.True(result.IsSuccess);
    Assert.NotNull(result.Value.Hash);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "CommitAsync_WithStagedChanges"`
Expected: FAIL.

- [ ] **Step 3: Implement GitCommitService**

`CommitAsync(message, ct)`:
1. Run `git diff --cached --name-only`. If empty output, return `Result.Failure("No staged changes to commit.")`.
2. Escape message: replace `"` with `\"`.
3. Run `git commit -m "<escaped>"`.
4. If success, parse hash from `git rev-parse HEAD`, count files from `git diff --cached --name-only` (before commit) or parse commit output.
5. Return `Result.Success(new CommitResult(hash, message, filesChanged))`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitCommitService.cs tests/GitMind.Infrastructure.Tests/GitCommitServiceTests.cs
git commit -m "feat(infra): add Git commit service"
```

---

## Task 6: Infrastructure — Git Branch Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitBranchService.cs`

**Interfaces:**
- Consumes: `IGitBranchService`, `BranchInfo` from Domain; `GitProcessRunner`.
- Produces: `GitBranchService` implementing `IGitBranchService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitBranchServiceTests.cs`:
```csharp
[Fact]
public async Task ListAsync_InRepo_ReturnsBranches()
{
    var dir = CreateTempGitRepoWithCommit();
    var runner = new GitProcessRunner();
    var service = new GitBranchService(runner, dir);
    var branches = await service.ListAsync(false, CancellationToken.None);
    Assert.NotEmpty(branches);
    Assert.Contains(branches, b => b.IsCurrent);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "ListAsync_InRepo"`
Expected: FAIL.

- [ ] **Step 3: Implement GitBranchService**

`ListAsync(includeRemote, ct)`: run `git branch` or `git branch -a`, parse `* branchname`, get hash via `git rev-parse`.
`CreateAsync(name, ct)`: validate name (regex `^[a-zA-Z0-9/_-]+$`), run `git branch <name>`.
`SwitchAsync(name, ct)`: run `git switch <name>`.
`DeleteAsync(name, force, ct)`: run `git branch -d` or `-D`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitBranchService.cs tests/GitMind.Infrastructure.Tests/GitBranchServiceTests.cs
git commit -m "feat(infra): add Git branch service"
```

---

## Task 7: Infrastructure — Git Remote Service

**Files:**
- Create: `src/GitMind.Infrastructure/Git/GitRemoteService.cs`

**Interfaces:**
- Consumes: `IGitRemoteService`, `RemoteInfo` from Domain; `GitProcessRunner`.
- Produces: `GitRemoteService` implementing `IGitRemoteService` with constructor `(GitProcessRunner runner, string rootPath)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Infrastructure.Tests/GitRemoteServiceTests.cs`:
```csharp
[Fact]
public async Task ListAsync_InRepoWithRemote_ReturnsRemotes()
{
    var dir = CreateTempGitRepoWithCommit();
    await RunGitAsync(dir, "remote add origin https://example.com/repo.git");
    var runner = new GitProcessRunner();
    var service = new GitRemoteService(runner, dir);
    var remotes = await service.ListAsync(CancellationToken.None);
    Assert.NotEmpty(remotes);
    Assert.Contains(remotes, r => r.Name == "origin");
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Infrastructure.Tests --filter "ListAsync_InRepoWithRemote"`
Expected: FAIL.

- [ ] **Step 3: Implement GitRemoteService**

`ListAsync(ct)`: run `git remote -v`, parse `name\turl (fetch/push)`.
`AddAsync(name, url, ct)`: run `git remote add <name> <url>`.
`CheckConnectionAsync(name, ct)`: run `git ls-remote <name>`, return success/failure.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Infrastructure.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Infrastructure/Git/GitRemoteService.cs tests/GitMind.Infrastructure.Tests/GitRemoteServiceTests.cs
git commit -m "feat(infra): add Git remote service"
```

---

## Task 8: Application — Git Diff and Commit Workflow Services

**Files:**
- Create: `src/GitMind.Application/DTOs/DiffDto.cs`
- Create: `src/GitMind.Application/DTOs/CommitDto.cs`
- Create: `src/GitMind.Application/Abstractions/IGitDiffService.cs`
- Create: `src/GitMind.Application/Abstractions/IGitCommitWorkflowService.cs`
- Create: `src/GitMind.Application/Services/GitDiffService.cs`
- Create: `src/GitMind.Application/Services/GitCommitWorkflowService.cs`

**Interfaces:**
- Produces: `DiffDto` with `Files` (IReadOnlyList of file path + change type), `RawDiff`, `Insertions`, `Deletions`.
- Produces: `CommitDto` with `Hash`, `Message`, `FilesChanged`.
- Produces: `IGitDiffService` with `Task<Result<DiffDto>> GetDiffAsync(bool staged, string? path, CancellationToken ct)`.
- Produces: `IGitCommitWorkflowService` with `Task<Result<CommitDto>> CommitAsync(string message, CancellationToken ct)`.

- [ ] **Step 1: Write the failing test**

Create `tests/GitMind.Application.Tests/GitDiffServiceTests.cs`:
```csharp
[Fact]
public async Task GetDiffAsync_NoChanges_ReturnsEmptyDiff()
{
    // Use fake detector and diff reader
    var service = new GitDiffService(fakeDetector, fakeDiffReaderFactory);
    var result = await service.GetDiffAsync(false, "/repo", CancellationToken.None);
    Assert.True(result.IsSuccess);
    Assert.Empty(result.Value.Files);
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GitMind.Application.Tests --filter "GetDiffAsync_NoChanges"`
Expected: FAIL.

- [ ] **Step 3: Implement application services**

`GitDiffService`: detects repo, creates diff reader via factory, maps `GitDiff` → `DiffDto`.
`GitCommitWorkflowService`: detects repo, creates commit service, maps `CommitResult` → `CommitDto`.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GitMind.Application.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.Application tests/GitMind.Application.Tests
git commit -m "feat(application): add Git diff and commit workflow services"
```

---

## Task 9: CLI — Diff, Stage, Commit Commands

**Files:**
- Create: `src/GitMind.CLI/Commands/DiffCommand.cs`
- Create: `src/GitMind.CLI/Commands/StageCommand.cs`
- Create: `src/GitMind.CLI/Commands/CommitCommand.cs`
- Modify: `src/GitMind.CLI/Commands/RootCommandFactory.cs`

- [ ] **Step 1: Implement DiffCommand**

`diff [--staged]` — prints file changes in Spectre.Console table with path, change type.

- [ ] **Step 2: Implement StageCommand**

`stage [files...]` or `stage --all` — stages specified files or all changes.

- [ ] **Step 3: Implement CommitCommand**

`commit -m <message>` — creates commit with given message. If no `-m`, prompts interactively.

- [ ] **Step 4: Register commands in RootCommandFactory**

- [ ] **Step 5: Build and test manually**

Run: `gitmind diff`, `gitmind stage .`, `gitmind commit -m "test"`
Expected: Works.

- [ ] **Step 6: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add diff, stage, and commit commands"
```

---

## Task 10: CLI — Branch and Remote Commands

**Files:**
- Create: `src/GitMind.CLI/Commands/BranchCommand.cs`
- Create: `src/GitMind.CLI/Commands/RemoteCommand.cs`
- Modify: `src/GitMind.CLI/Commands/RootCommandFactory.cs`

- [ ] **Step 1: Implement BranchCommand**

`branch list`, `branch create <name>`, `branch switch <name>`, `branch delete <name>`.

- [ ] **Step 2: Implement RemoteCommand**

`remote list`, `remote add <name> <url>`, `remote check <name>`.

- [ ] **Step 3: Register commands**

- [ ] **Step 4: Build and test manually**

Run: `gitmind branch list`, `gitmind remote list`
Expected: Works.

- [ ] **Step 5: Commit**

```bash
git add src/GitMind.CLI
git commit -m "feat(cli): add branch and remote commands"
```

---

## Task 11: Integration Tests

**Files:**
- Create: `tests/GitMind.Integration.Tests/GitEngineTests.cs`

- [ ] **Step 1: Write integration tests**

Test: init repo → modify file → stage → commit → verify git log.

- [ ] **Step 2: Run all tests**

Run: `dotnet test GitMind.sln`
Expected: All pass.

- [ ] **Step 3: Commit**

```bash
git add tests/GitMind.Integration.Tests
git commit -m "test: add Git Engine integration tests"
```

---

## Self-Review Checklist

- [ ] Every spec requirement for Phase 2 has a corresponding task.
- [ ] No task depends on a later task's output.
- [ ] All interfaces referenced in later tasks defined in earlier tasks.
- [ ] Review Focus items 1-5 each have a test.
- [ ] Plan length proportional to Phase 2 scope.

---

## Execution Handoff

Plan saved to `docs/superpowers/plans/2026-12-30-phase2-git-engine.md`. Execution method: **Native** (already chosen). Ready to implement?