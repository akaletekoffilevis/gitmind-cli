using GitMind.Domain.Enums;

namespace GitMind.Domain.Entities;

public record SyncStatus(
    SyncState State,
    int CommitsAhead,
    int CommitsBehind,
    string? RemoteName,
    string? Branch
);