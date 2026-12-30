using GitMind.Domain.Entities;

namespace GitMind.Domain.Entities;

public record GitDiff(
    IReadOnlyList<GitFileChange> Files,
    string RawDiff,
    int TotalInsertions,
    int TotalDeletions
);