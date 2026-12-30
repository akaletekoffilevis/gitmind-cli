namespace GitMind.Application.DTOs;

public record DiffFileDto(
    string Path,
    string ChangeType,
    string? OldPath
);

public record DiffDto(
    IReadOnlyList<DiffFileDto> Files,
    string RawDiff,
    int Insertions,
    int Deletions
);