namespace GitMind.Application.DTOs;

public record SyncDto(
    string State,
    int CommitsAhead,
    int CommitsBehind,
    string? RemoteName,
    string? Branch
);