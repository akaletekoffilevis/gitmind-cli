namespace GitMind.Domain.Entities;

public record RepositoryInfo(
    string RootPath,
    string Branch,
    bool IsDetachedHead,
    bool HasCommits
);