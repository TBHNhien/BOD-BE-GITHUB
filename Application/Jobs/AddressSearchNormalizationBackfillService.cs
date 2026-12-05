using Application.Interfaces.Repositories.System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Application.Jobs;

public class AddressSearchNormalizationBackfillService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AddressSearchNormalizationBackfillService> _logger;

    public AddressSearchNormalizationBackfillService(
        IServiceScopeFactory scopeFactory,
        ILogger<AddressSearchNormalizationBackfillService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "AddressSearchNormalizationBackfillService starting up and checking for missing normalized address search text.");

            using var scope = _scopeFactory.CreateScope();

            var provinceRepository = scope.ServiceProvider.GetRequiredService<IVietnamProvinceRepository>();
            var wardRepository = scope.ServiceProvider.GetRequiredService<IVietnamWardRepository>();

            var provinceMissingCount = await provinceRepository.CountAsync(
                x => string.IsNullOrWhiteSpace(x.NameSearchNormalized),
                cancellationToken);

            if (provinceMissingCount > 0)
            {
                _logger.LogInformation(
                    "Found {Count} provinces missing normalized search text. Starting backfill.",
                    provinceMissingCount);

                var updated = await provinceRepository.RebuildNameSearchNormalizedAsync(cancellationToken);

                _logger.LogInformation("Completed province backfill. Updated {Updated} provinces.", updated);
            }

            var wardMissingCount = await wardRepository.CountAsync(
                x => string.IsNullOrWhiteSpace(x.NameSearchNormalized),
                cancellationToken);

            if (wardMissingCount > 0)
            {
                _logger.LogInformation(
                    "Found {Count} wards missing normalized search text. Starting backfill.",
                    wardMissingCount);

                var updated = await wardRepository.RebuildNameSearchNormalizedAsync(cancellationToken);

                _logger.LogInformation("Completed ward backfill. Updated {Updated} wards.", updated);
            }

            if (provinceMissingCount == 0 && wardMissingCount == 0)
            {
                _logger.LogInformation("No address records require search normalization backfill.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during address search normalization backfill.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
