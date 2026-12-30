namespace GitMind.Domain.Entities;

public record BranchInfo(
    string Name,
    bool IsCurrent,
    bool IsRemote,
    string LastCommitHash
);