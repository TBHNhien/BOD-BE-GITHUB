using System.Reflection;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Consumers.Queue;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class MassTransitConfiguration
{
    public static void SetupMassTransit(this IServiceCollection services, IConfiguration configuration)
    {
        var azureConfig = configuration.GetSection(nameof(AzureConfig)).Get<AzureConfig>();
        var useAzureServiceBus = !string.IsNullOrWhiteSpace(azureConfig?.ServiceBus?.ConnectionString) && 
                                 !azureConfig.ServiceBus.ConnectionString.Contains("mock.servicebus");

        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();
            x.AddConsumer<EmailConsumer>();

            if (useAzureServiceBus && azureConfig?.ServiceBus != null)
            {
                var rateLimit = azureConfig.ServiceBus.RateMessageLimit;
                var rateLimitInterval = azureConfig.ServiceBus.RateMessageLimitIntervalInSeconds;
                var concurrentLimit = azureConfig.ServiceBus.ConcurrentMessageLimit;

                x.UsingAzureServiceBus((ctx, cfg) =>
                {
                    cfg.Host(azureConfig.ServiceBus.ConnectionString);
                    cfg.UseServiceBusMessageScheduler();

                    cfg.ReceiveEndpoint(MassTransitConstants.EmailQueueName, e =>
                    {
                        e.ConfigureConsumeTopology = false;
                        e.UseRateLimit(rateLimit, TimeSpan.FromSeconds(rateLimitInterval));
                        e.UseConcurrencyLimit(concurrentLimit);
                        e.UseMessageRetry(retry => { retry.Interval(3, TimeSpan.FromSeconds(5)); });
                        e.UseInMemoryOutbox(ctx);
                        e.ConfigureConsumer<EmailConsumer>(ctx);
                    });

                    cfg.ConfigureEndpoints(ctx);
                });
            }
            else
            {
                x.UsingInMemory((ctx, cfg) =>
                {
                    cfg.ReceiveEndpoint(MassTransitConstants.EmailQueueName, e =>
                    {
                        e.UseMessageRetry(retry => { retry.Interval(3, TimeSpan.FromSeconds(5)); });
                        e.UseInMemoryOutbox(ctx);
                        e.ConfigureConsumer<EmailConsumer>(ctx);
                    });
                    cfg.ConfigureEndpoints(ctx);
                });
            }
        });
    }
}