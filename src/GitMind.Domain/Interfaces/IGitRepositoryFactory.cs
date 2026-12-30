using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitRepositoryFactory
{
    IGitRepository Create(string rootPath);
}