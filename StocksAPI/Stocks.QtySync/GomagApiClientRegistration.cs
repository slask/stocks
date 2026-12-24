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

                client.BaseAddress = new Uri(url);
                client.DefaultRequestHeaders.Add("ApiKey", apiKey);
                client.DefaultRequestHeaders.Add("ApiShop", apiUsername);

                // HttpClient.Timeout would cover all attempts together, so the timeout is set per attempt below
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddResilienceHandler("external-api", pipeline =>
            {
                // Retries network errors, timeouts, 408, 429 and 5xx responses
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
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
