using Application.Common.Configs;
using Application.Jobs;
using FluentValidation;
using FluentValidation.AspNetCore;
using Mapster;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System.Reflection;
using Application.Handlers.Auth.Commands;
using Application.Common.Behaviors;
using Application.Handlers.Projects.Services;
using Application.Handlers.Projects.DTOs;
namespace Application;

public static class ConfigureServices
{
    public static void AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        ProjectValidationExtensions.ConfigureLocalizedDisplayNames();
        var assembly = Assembly.GetExecutingAssembly();
        var mapsterSettings = TypeAdapterConfig.GlobalSettings;
        mapsterSettings.Default.MaxDepth(3);
        mapsterSettings.Scan(assembly);

        services.AddFluentValidationAutoValidation()
                .AddValidatorsFromAssemblyContaining<LoginCommand>();

        services.AddMediatR(options => { 
            options.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            options.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddScoped<ProjectSuggestedCostService>();
        services.AddScoped<ProjectFinanceRollup>();
        services.AddScoped<ProjectDossierService>();
        services.AddScoped<ProjectDossierReader>();
        services.Configure<DocumentCleanupConfig>(configuration.GetSection(DocumentCleanupConfig.SectionName));

        services.AddQuartz(cfg =>
        {
			// Persistent store ensures Job/Trigger state survives server restarts
			// and unlocks Misfire Handling (WithMisfireHandlingInstructionFireAndProceed)
			cfg.UsePersistentStore(store =>
            {
                store.UsePostgres(postgres =>
                {
                    postgres.ConnectionString = configuration.GetConnectionString("Default")!;
                    postgres.TablePrefix = "qrtz_";
                });
                store.UseNewtonsoftJsonSerializer();
            });
            cfg.AddTaskSchedulers(configuration);
        });
        services.AddQuartzHostedService(options => { options.WaitForJobsToComplete = true; });

        services.AddSignalR();
        services.SetupMassTransit(configuration);
        services.AddHostedService<AddressSearchNormalizationBackfillService>();
    }

    private static void AddTaskSchedulers(this IServiceCollectionQuartzConfigurator cfg, IConfiguration configuration)
    {
        //================= AUDIT LOG ============================
        cfg.ScheduleJob<RemoveAuditLogCarryJob>(trigger => trigger
            .WithIdentity(nameof(RemoveAuditLogCarryJob))
            .WithCronSchedule("0 0 2 * * ?") // run every day at 02:00
            .WithDescription("Cleanup audit logs older than 2 months")
        );

        //================= HR SYSTEM SYNC =======================
        var hrCron = configuration.GetSection(HrSyncConfig.SectionName).GetValue<string>(nameof(HrSyncConfig.CronExpression));
        if (string.IsNullOrWhiteSpace(hrCron))
            hrCron = "0 0/15 * * * ?";

        cfg.ScheduleJob<SyncHrDataJob>(trigger => trigger
            .WithIdentity(nameof(SyncHrDataJob))
            .WithCronSchedule(hrCron, x => x.WithMisfireHandlingInstructionDoNothing())
            .WithDescription("Sync departments and employees from HR System")
        );

        //================= SHAREPOINT DOCUMENT SYNC =============
        var sharePointSection = configuration.GetSection(SharePointSyncConfig.SectionName);
        var sharePointCron = sharePointSection.GetValue<string>(nameof(SharePointSyncConfig.CronExpression));
        if (string.IsNullOrWhiteSpace(sharePointCron))
            sharePointCron = "0 0 2 * * ?";

        var sharePointTimeZone = ResolveTimeZone(
            sharePointSection.GetValue<string>(nameof(SharePointSyncConfig.TimeZoneId)));

        cfg.ScheduleJob<SyncSharePointDocumentsJob>(trigger => trigger
            .WithIdentity(nameof(SyncSharePointDocumentsJob))
            .WithCronSchedule(sharePointCron, x => x
                .InTimeZone(sharePointTimeZone)
                .WithMisfireHandlingInstructionDoNothing())
            .WithDescription("Daily scheduled reconciliation sync for SharePoint documents")
        );

        var webhookRenewCron = sharePointSection.GetValue<string>(nameof(SharePointSyncConfig.WebhookRenewCronExpression));
        if (string.IsNullOrWhiteSpace(webhookRenewCron))
            webhookRenewCron = "0 0 */12 * * ?";

        cfg.ScheduleJob<RenewSharePointWebhookJob>(trigger => trigger
            .WithIdentity(nameof(RenewSharePointWebhookJob))
            .WithCronSchedule(webhookRenewCron, x => x
                .InTimeZone(sharePointTimeZone)
                .WithMisfireHandlingInstructionDoNothing())
            .WithDescription("Ensure and renew Microsoft Graph webhook subscription for SharePoint documents")
        );

        //================= AI KNOWLEDGE INDEX ===================
        var knowledgeCron = configuration.GetSection(AiKnowledgeConfig.SectionName)
            .GetValue<string>(nameof(AiKnowledgeConfig.IndexCronExpression));
        if (string.IsNullOrWhiteSpace(knowledgeCron))
            knowledgeCron = AiKnowledgeConfig.DefaultIndexCronExpression;

        cfg.ScheduleJob<IndexAiKnowledgeJob>(trigger => trigger
            .WithIdentity(nameof(IndexAiKnowledgeJob))
            .WithCronSchedule(knowledgeCron, x => x.WithMisfireHandlingInstructionDoNothing())
            .WithDescription("Send the company document library to ContextHub for the AI assistant's search_knowledge tool")
        );

        //================= DOCUMENT BLOB CLEANUP ================
        var cleanupSection = configuration.GetSection(DocumentCleanupConfig.SectionName);
        var cleanupCron = cleanupSection.GetValue<string>(nameof(DocumentCleanupConfig.CronExpression));
        if (string.IsNullOrWhiteSpace(cleanupCron))
            cleanupCron = DocumentCleanupConfig.DefaultCronExpression;

        var cleanupTimeZone = ResolveTimeZone(
            cleanupSection.GetValue<string>(nameof(DocumentCleanupConfig.TimeZoneId)));

        cfg.ScheduleJob<PurgeDeletedDocumentBlobsJob>(trigger => trigger
            .WithIdentity(nameof(PurgeDeletedDocumentBlobsJob))
            .WithCronSchedule(cleanupCron, x => x
                .InTimeZone(cleanupTimeZone)
                .WithMisfireHandlingInstructionDoNothing())
            .WithDescription("Purge physical blobs for soft-deleted company and product documents older than retention period")
        );
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        var candidates = new[]
        {
            string.IsNullOrWhiteSpace(timeZoneId) ? "Asia/Ho_Chi_Minh" : timeZoneId.Trim(),
            "Asia/Ho_Chi_Minh",
            "SE Asia Standard Time"
        };

        foreach (var id in candidates)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
    }
}
