namespace GitMind.Domain.Enums;

public enum SyncState
{
    UpToDate,
    Ahead,
    Behind,
    Diverged,
    NoRemote,
    NoCommits
}