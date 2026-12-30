using GitMind.Domain.Interfaces;

namespace GitMind.Domain.Interfaces;

public interface IGitServiceFactory
{
    IGitDiffReader CreateDiffReader(string rootPath);
    IGitStagingService CreateStagingService(string rootPath);
    IGitCommitService CreateCommitService(string rootPath);
    IGitBranchService CreateBranchService(string rootPath);
    IGitRemoteService CreateRemoteService(string rootPath);
    ISyncService CreateSyncService(string rootPath);
}