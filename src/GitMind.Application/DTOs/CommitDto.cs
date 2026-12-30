namespace GitMind.Application.DTOs;

public record CommitDto(
    string Hash,
    string Message,
    int FilesChanged
);