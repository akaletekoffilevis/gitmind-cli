namespace GitMind.Domain.Entities;

public record RemoteInfo(
    string Name,
    string FetchUrl,
    string PushUrl
);