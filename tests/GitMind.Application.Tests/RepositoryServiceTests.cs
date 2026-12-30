using GitMind.Application.Services;
using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;
using Xunit;

namespace GitMind.Application.Tests;

public class FakeDetector : IGitRepositoryDetector
{
    private readonly RepositoryInfo? _info;
    public FakeDetector(RepositoryInfo? info) => _info = info;
    public Task<RepositoryInfo?> DetectAsync(string path, CancellationToken ct = default)
        => Task.FromResult(_info);
}

public class FakeRepository : IGitRepository
{
    private readonly RepositoryStatus _status;
    public FakeRepository(RepositoryStatus status) => _status = status;
    public Task<RepositoryStatus> GetStatusAsync(CancellationToken ct = default) => Task.FromResult(_status);
    public Task<string> GetBranchAsync(CancellationToken ct = default) => Task.FromResult("main");
}

public class FakeFactory : IGitRepositoryFactory
{
    private readonly RepositoryStatus _status;
    public FakeFactory(RepositoryStatus status) => _status = status;
    public IGitRepository Create(string rootPath) => new FakeRepository(_status);
}

public class RepositoryServiceTests
{
    [Fact]
    public async Task GetCurrentRepositoryAsync_NotInRepo_ReturnsFailure()
    {
        var detector = new FakeDetector(null);
        var factory = new FakeFactory(new RepositoryStatus(true, 0, 0, 0, 0));
        var service = new RepositoryService(detector, factory);
        var result = await service.GetCurrentRepositoryAsync("/not-a-repo", CancellationToken.None);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task GetCurrentRepositoryAsync_InRepo_ReturnsSuccess()
    {
        var info = new RepositoryInfo("/repo", "main", false, true);
        var detector = new FakeDetector(info);
        var factory = new FakeFactory(new RepositoryStatus(true, 0, 0, 0, 0));
        var service = new RepositoryService(detector, factory);
        var result = await service.GetCurrentRepositoryAsync("/repo", CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal("/repo", result.Value.RootPath);
        Assert.Equal("main", result.Value.Branch);
    }
}