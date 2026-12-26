using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Stocks.QtySync;

public static class GomagApiClientRegistration
{
    public static IServiceCollection AddExternalApiClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<GomagApiClient>(client =>
            {
                var url = configuration["EXTERNAL_API_URL"] ?? throw new InvalidOperationException("External API URL not found.");
                var apiKey = configuration["EXTERNAL_API_KEY"] ?? throw new InvalidOperationException("External API key not found.");
                var apiUsername = configuration["EXTERNAL_API_USERNAME"] ?? throw new InvalidOperationException("External API username not found.");

                // Request paths are relative, so the base address needs the trailing slash
                client.BaseAddress = new Uri(url.EndsWith('/') ? url : url + "/");
                client.DefaultRequestHeaders.Add("ApiKey", apiKey);
                client.DefaultRequestHeaders.Add("ApiShop", apiUsername);
                // Gomag asks for a User-Agent and HttpClient does not send one by default
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Stocks.QtySync/1.0");

                // HttpClient.Timeout would cover all attempts together, so the timeout is set per attempt below
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddResilienceHandler("external-api", pipeline =>
            {
                // Retries network errors, timeouts, 408, 429 and 5xx responses.
                // Requests that are not repeatable are only retried on 429, where Gomag rejected them unprocessed.
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    ShouldHandle = args =>
                    {
                        var notRepeatable = args.Context.GetRequestMessage() is { } request
                            && request.Options.TryGetValue(GomagApiClient.NotRepeatable, out var value)
                            && value;

                        return ValueTask.FromResult(notRepeatable
                            ? args.Outcome.Result?.StatusCode == HttpStatusCode.TooManyRequests
                            : HttpClientResiliencePredicates.IsTransient(args.Outcome));
                    },
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(3),
                    BackoffType = DelayBackoffType.Constant,
                    UseJitter = false,
                    // Keep the 3 seconds even if the server sends a Retry-After header
                    ShouldRetryAfterHeader = false
                });

                pipeline.AddTimeout(TimeSpan.FromSeconds(30));
            });

        return services;
    }
}
