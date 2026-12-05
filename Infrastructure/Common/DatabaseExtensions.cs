using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Common;

public static class DatabaseExtensions
{
    extension(IApplicationBuilder builder)
    {
        public async Task UseAutoMigrateDatabase<TDbContext>() where TDbContext : DbContext
        {
            using var serviceScope =
                builder.ApplicationServices.GetRequiredService<IServiceScopeFactory>().CreateScope();

            var provider = serviceScope.ServiceProvider;

            var logger = provider.GetRequiredService<ILogger<TDbContext>>();
            var dbContext = provider.GetRequiredService<TDbContext>();

            try
            {
                logger.LogInformation(
                    "Migrating database associated with context {DbContextName}",
                    typeof(TDbContext).Name
                );

                await dbContext.Database.MigrateAsync();

                var quartzScriptPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Infrastructure", "Scripts", "quartz_tables_postgres.sql");
                if (File.Exists(quartzScriptPath))
                {
                    logger.LogInformation("Executing Quartz PostgreSQL script...");
                    var script = await File.ReadAllTextAsync(quartzScriptPath);
                    await dbContext.Database.ExecuteSqlRawAsync(script);
                }

                logger.LogInformation(
                    "Database migration completed for {DbContextName}",
                    typeof(TDbContext).Name
                );
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "An error occurred while migrating or initializing the dbContext {DbContextName}",
                    typeof(TDbContext).Name
                );
                throw;
            }
        }

        public async Task UseAutoRunSeedCommand<TSeedRequest>() where TSeedRequest : new()
        {
            using var serviceScope =
                builder.ApplicationServices.GetRequiredService<IServiceScopeFactory>().CreateScope();

            var provider = serviceScope.ServiceProvider;

            var logger = provider.GetRequiredService<ILogger<TSeedRequest>>();
            var mediator = provider.GetService<IMediator>();

            try
            {
                if (mediator != null)
                {
                    logger.LogInformation(
                        "Starting seeding data with {SeedRequestName}...",
                        typeof(TSeedRequest).Name
                    );

                    await mediator.Send(new TSeedRequest());

                    logger.LogInformation(
                        "Successfully seeded data with {SeedRequestName}.",
                        typeof(TSeedRequest).Name
                    );
                }
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "An error occurred while seeding data with {SeedRequestName}.",
                    typeof(TSeedRequest).Name
                );
            }
        }
    }
}
