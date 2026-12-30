namespace GitMind.Domain.Enums;

public enum RepositoryState
{
    Clean,
    Dirty,
    NoCommits,
    DetachedHead,
    Unknown
}