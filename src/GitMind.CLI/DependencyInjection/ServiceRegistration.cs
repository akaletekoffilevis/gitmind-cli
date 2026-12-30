using GitMind.Application.Abstractions;
using GitMind.Application.Services;
using GitMind.Domain.Interfaces;
using GitMind.Infrastructure.AI;
using GitMind.Infrastructure.Git;
using GitMind.Infrastructure.GitHub;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;

namespace GitMind.CLI.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection AddGitMindServices(this IServiceCollection services)
    {
        services.AddSingleton<GitProcessRunner>();
        services.AddSingleton<IGitRepositoryFactory, GitRepositoryFactory>();
        services.AddSingleton<IGitServiceFactory, GitServiceFactory>();
        services.AddSingleton<IAIProviderFactory, AIProviderFactory>();
        services.AddSingleton<HttpClient>();
        services.AddTransient<IGitRepositoryDetector, GitRepositoryDetector>();
        services.AddTransient<IRepositoryService, Application.Services.RepositoryService>();
        services.AddTransient<IGitDiffService, GitDiffService>();
        services.AddTransient<IGitCommitWorkflowService, GitCommitWorkflowService>();
        services.AddTransient<IAIAnalysisService, AIAnalysisService>();
        services.AddTransient<ISyncWorkflowService, SyncWorkflowService>();
        services.AddTransient<IGitHubPRService, GitHubPRService>();
        return services;
    }
}