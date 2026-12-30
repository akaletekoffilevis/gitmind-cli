using GitMind.Domain.Enums;

namespace GitMind.Domain.Entities;

public record GitFileChange(
    string Path,
    FileChangeType ChangeType,
    string? OldPath
);