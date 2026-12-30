namespace GitMind.Domain.Entities;

public record RepositoryStatus(
    bool IsClean,
    int StagedCount,
    int ModifiedCount,
    int UntrackedCount,
    int DeletedCount
);