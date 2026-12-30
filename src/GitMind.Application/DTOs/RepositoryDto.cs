using GitMind.Domain.Entities;

namespace GitMind.Application.DTOs;

public record RepositoryDto(
    string RootPath,
    string Branch,
    GitMind.Domain.Enums.RepositoryState State,
    int StagedCount,
    int ModifiedCount,
    int UntrackedCount
);