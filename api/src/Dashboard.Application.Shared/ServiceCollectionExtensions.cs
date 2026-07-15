using Dashboard.Application.Shared.Polling;
using Dashboard.Application.Shared.Services.GithubService;
using Dashboard.Application.Shared.Services.SlackService;
using Dashboard.Application.Shared.Webhooks;
using Microsoft.Extensions.DependencyInjection;

namespace Dashboard.Application.Shared;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Wires up everything common to the app: GitHub webhook/polling ingestion and the Slack
    /// notifier. The SignalR broadcaster is registered separately by the app project, since its
    /// concrete implementation depends on the app's own Hub type.
    /// </summary>
    public static IServiceCollection AddDashboardSharedServices(this IServiceCollection services)
    {
        services.AddScoped<GithubWebhookProcessor>();
        services.AddSingleton<GithubAppAuthenticator>();
        services.AddHttpClient<GithubActionsPollingClient>();
        services.AddHttpClient<GithubRepositoryLister>();
        services.AddScoped<IAvailableRepositoryLister>(sp => sp.GetRequiredService<GithubRepositoryLister>());
        services.AddHttpClient<ISlackNotifier, SlackNotifier>();
        services.AddHostedService<WorkflowRunPollingWorker>();

        return services;
    }
}
