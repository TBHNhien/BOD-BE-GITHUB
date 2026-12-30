using Application.Common.Configs;
using Application.Common.Constants;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Interceptors;
using Infrastructure.Repositories.Business;
using Infrastructure.Repositories.System;
using Infrastructure.Security;
using Infrastructure.Security.Authorization;
using Infrastructure.Services;
using Infrastructure.Services.AiChat;
using Infrastructure.Services.Mcp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public static class ConfigureServices
{
    public static void AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(AppConstants.DbCsKey)!;

        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddDbContext<MebiCoreDbContext>((sp, options) => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>())
        );
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<MebiCoreDbContext>());
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<ApplicationRole>()
            .AddUserManager<UserManager<ApplicationUser>>()
            .AddRoleManager<RoleManager<ApplicationRole>>()
            .AddEntityFrameworkStores<MebiCoreDbContext>();
        services.AddScoped<IDbContextResolver, EfDbContextResolver>();
        services.AddKeyedTransient<IDapperService>(AppConstants.DbCsKey,
            (_, _) => new DapperService(connectionString));
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.Configure<FacebookConfig>(configuration.GetSection(nameof(FacebookConfig)));
        services.Configure<OpenIddictConfig>(configuration.GetSection(nameof(OpenIddictConfig)));
        services.Configure<AzureConfig>(configuration.GetSection(nameof(AzureConfig)));
        services.Configure<HrSyncConfig>(configuration.GetSection(HrSyncConfig.SectionName));
        services.Configure<SharePointSyncConfig>(configuration.GetSection(SharePointSyncConfig.SectionName));
        services.Configure<AiChatConfig>(configuration.GetSection(AiChatConfig.SectionName));

        services.AddHttpClient<IAiChatClient, AiChatClient>((sp, client) =>
        {
            var config = sp.GetRequiredService<IOptions<AiChatConfig>>().Value;
            client.Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds > 0
                ? config.TimeoutSeconds
                : AiChatConfig.DefaultTimeoutSeconds);
            client.MaxResponseContentBufferSize = 2 * 1024 * 1024;
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RedactLoggedHeaders(_ => true);

        services.Configure<AiKnowledgeConfig>(configuration.GetSection(AiKnowledgeConfig.SectionName));
        services.AddHttpClient<IContextHubClient, ContextHubClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(100);
            client.MaxResponseContentBufferSize = 8 * 1024 * 1024;
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RedactLoggedHeaders(_ => true);

        services.AddHttpClient<IHrSystemClient, HrSystemClient>((sp, client) =>
        {
            var hrConfig = configuration.GetSection(HrSyncConfig.SectionName).Get<HrSyncConfig>() ?? new HrSyncConfig();
            var timeoutSeconds = hrConfig.TimeoutSeconds > 0 ? hrConfig.TimeoutSeconds : 30;
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });

        services.AddSingleton<IDateTimeService, DateTimeService>();
        services.AddSingleton<IMemoryCachingService, MemoryCachingService>();
        services.AddSingleton<IRefreshTokenCachingService, RefreshTokenCachingService>();
        services.AddSingleton<IHelperService, HelperService>();
        services.AddSingleton<IStorageService, LocalStorageService>();
        services.AddSingleton<IStorageService, ProjectPrivateStorageService>();
        services.AddSingleton<IStorageService, AccountingPrivateStorageService>();
        services.AddSingleton<DocumentPrivateStorageService>();
        services.AddSingleton<IStorageService>(sp => sp.GetRequiredService<DocumentPrivateStorageService>());
        services.AddSingleton<IDocumentDirectUploadService>(sp => sp.GetRequiredService<DocumentPrivateStorageService>());
        services.AddSingleton<ProductPrivateStorageService>();
        services.AddSingleton<IStorageService>(sp => sp.GetRequiredService<ProductPrivateStorageService>());
        services.AddSingleton<IProductDocumentStorageService>(sp => sp.GetRequiredService<ProductPrivateStorageService>());
        services.AddSingleton<IStorageService, AiChatPrivateStorageService>();
        services.AddSingleton<IStorageService, AopPrivateStorageService>();
        services.AddSingleton<IStorageService, ExternalStorageService>();
        services.AddSingleton<IStorageService, AzureBlobStorageService>();
        services.AddSingleton<IFileService, FileService>();
        services.AddSingleton<IMcpTokenService, McpTokenService>();
        services.AddSingleton<IUserPolicyCache, UserPolicyCache>();
        services.AddScoped<IMcpCallerResolver, McpCallerResolver>();
        services.AddScoped<AiBusinessToolExecutor>();
        services.AddScoped<AiKnowledgeService>();
        services.AddScoped<IAiKnowledgeService>(sp => sp.GetRequiredService<AiKnowledgeService>());
        services.AddScoped<AiSalesToolExecutor>();
        services.AddScoped<IAiDocumentToolExecutor, AiDocumentToolExecutor>();
        services.AddScoped<IMcpDocumentSource, CompanyMcpDocumentSource>();
        services.AddScoped<IMcpDocumentSource, ProjectMcpDocumentSource>();
        services.AddScoped<IMcpDocumentSource, AccountingMcpDocumentSource>();
        services.AddScoped<IMcpDocumentSource, ProductMcpDocumentSource>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IExcelService, ExcelService>();
        services.AddScoped<IUserAccountService, UserAccountService>();
        services.AddScoped<IExecutiveDashboardService, ExecutiveDashboardService>();
        services.AddScoped<ISaasPortfolioService, SaasPortfolioService>();
        services.AddScoped<ICrmQueryService, CrmQueryService>();
        services.AddScoped<IEntityLogoService, EntityLogoService>();
        services.AddScoped<IHrSyncService, HrSyncService>();
        services.AddScoped<ISharePointDocumentClient, SharePointDocumentClient>();
        services.AddScoped<ISharePointDocumentSyncService, SharePointDocumentSyncService>();
        services.AddSingleton<SharePointWebhookSyncCoordinator>();
        services.AddSingleton<ISharePointWebhookSyncCoordinator>(sp =>
            sp.GetRequiredService<SharePointWebhookSyncCoordinator>());
        services.AddHostedService(sp => sp.GetRequiredService<SharePointWebhookSyncCoordinator>());
        services.AddHttpClient<IEmailService, PostmarkEmailService>((sp, client) =>
        {
            client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<MailConfig>>().Value.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(60);
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RedactLoggedHeaders(_ => true);

        services.AddScoped<IUnitOfWork, EfUnitOfWork<MebiCoreDbContext>>();
        services.AddScoped<IAiChatConversationRepository, AiChatConversationRepository>();
        services.AddScoped<IAiChatExchangeRepository, AiChatExchangeRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductDocumentRepository, ProductDocumentRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectDossierRepository, ProjectDossierRepository>();
        services.AddScoped<IResourceRoleRepository, ResourceRoleRepository>();
        services.AddScoped<ICompanyExpenseRepository, CompanyExpenseRepository>();
        services.AddScoped<ICompanyExpenseCategoryRepository, CompanyExpenseCategoryRepository>();
        services.AddScoped<IAccountingDocumentCategoryRepository, AccountingDocumentCategoryRepository>();
        services.AddScoped<IAccountingDocumentRepository, AccountingDocumentRepository>();
        services.AddScoped<IDocumentFolderRepository, DocumentFolderRepository>();
        services.AddScoped<ICompanyDocumentRepository, CompanyDocumentRepository>();
        services.AddScoped<IDocumentSyncLogRepository, DocumentSyncLogRepository>();
        services.AddScoped<ISharePointSyncSettingRepository, SharePointSyncSettingRepository>();
        services.AddScoped<IMonthlyMetricSheetRepository, MonthlyMetricSheetRepository>();
        services.AddScoped<ISaasCategoryRepository, SaasCategoryRepository>();
        services.AddScoped<ISaasSubscriptionRepository, SaasSubscriptionRepository>();
        services.AddScoped<ISaasContractRepository, SaasContractRepository>();
        services.AddScoped<ISaasPaymentScheduleRepository, SaasPaymentScheduleRepository>();
        services.AddScoped<ISaasReceiptRepository, SaasReceiptRepository>();
        services.AddScoped<IPartnerRepository, PartnerRepository>();
        services.AddScoped<IPartnerContactRepository, PartnerContactRepository>();
        services.AddScoped<IIndustryRepository, IndustryRepository>();
        services.AddScoped<IHrDepartmentRepository, HrDepartmentRepository>();
        services.AddScoped<IHrEmployeeRepository, HrEmployeeRepository>();
        services.AddScoped<IHrSyncLogRepository, HrSyncLogRepository>();
        services.AddScoped<ICrmLeadRepository, CrmLeadRepository>();
        services.AddScoped<ICrmOpportunityRepository, CrmOpportunityRepository>();
        services.AddScoped<ICrmOpportunityStageHistoryRepository, CrmOpportunityStageHistoryRepository>();
        services.AddScoped<IOrgUnitRepository, OrgUnitRepository>();
        services.AddScoped<IAopPlanRepository, AopPlanRepository>();
        services.AddScoped<IFileAttachmentRepository, FileAttachmentRepository>();
        services.AddScoped<IJwtRefreshTokenRepository, JwtRefreshTokenRepository>();
        services.AddScoped<IOtpTokenRepository, OtpTokenRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ISettingRepository, SettingRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserGroupRepository, UserGroupRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IPolicyRepository, PolicyRepository>();
        services.AddScoped<IRolePolicyRepository, RolePolicyRepository>();
        services.AddScoped<IUserAiPermissionRepository, UserAiPermissionRepository>();
        services.AddScoped<IVietnamProvinceRepository, VietnamProvinceRepository>();
        services.AddScoped<IVietnamWardRepository, VietnamWardRepository>();
        services.AddScoped<ICurrentOperationService, CurrentOperationService>();
        services.AddScoped<IApiClient, ApiClient>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccessTokenBlacklistService, AccessTokenBlacklistService>();
    }
}
