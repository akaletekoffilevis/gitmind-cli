namespace GitMind.Domain.Entities;

public record CommitResult(
    string Hash,
    string Message,
    int FilesChanged
);