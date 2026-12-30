using System.Reflection;
using Domain.Entities.Base;
using Domain.Entities.Business;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore.Converters;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Infrastructure.EntityFrameworkCore;

// ReSharper disable once InconsistentNaming
public class MebiCoreDbContext(DbContextOptions<MebiCoreDbContext> options, ILogger<MebiCoreDbContext> logger)
    : IdentityDbContext<
        ApplicationUser,
        ApplicationRole,
        ulong,
        IdentityUserClaim<ulong>,
        ApplicationUserRole,
        IdentityUserLogin<ulong>,
        IdentityRoleClaim<ulong>,
        IdentityUserToken<ulong>
    >(options)
{
    private bool _ignoreSoftDeleteFilter;

    public DatabaseFacade DbInstance => Database;

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        const int maxRetries = 5; // tránh lặp vô hạn khi bị spam cập nhật
        var attempt = 0;

        while (true)
            try
            {
                return await base.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex) when (attempt++ < maxRetries)
            {
                logger.LogWarning(
                    ex, "Concurrency conflict on {saveChangesAsyncName} (attempt {attempt}/{maxRetries}).",
                    nameof(SaveChangesAsync), attempt, maxRetries
                );

                // --- Strategy: DATABASE WINS ---
                // Nạp lại giá trị mới nhất từ DB cho mọi entry bị conflict rồi thử save lại.
                foreach (var entry in ex.Entries)
                    // Nếu entity đã bị xóa ngoài DB, ReloadAsync sẽ ném lỗi → để vòng catch ngoài xử lý
                    await entry.ReloadAsync(cancellationToken);
                // --- Strategy: CLIENT WINS (alternative) ---
                // Giữ nguyên giá trị hiện tại của client; chỉ cập nhật OriginalValues
                // để EF xem thay đổi của client là mới nhất.
                // foreach (var entry in ex.Entries)
                // {
                //     var dbValues = await entry.GetDatabaseValuesAsync(cancellationToken);
                //     if (dbValues != null)
                //     {
                //         entry.OriginalValues.SetValues(dbValues);
                //     }
                // }
                // (Chọn một trong hai chiến lược; đừng dùng cả hai)
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"{nameof(SaveChangesAsync)} failed.");
                throw;
            }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Don't move below line to anywhere, this must be placed at the beginning
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseOpenIddict<ulong>();
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        // Fix OpenIddict Id column casing for PostgreSQL
        modelBuilder.Entity<OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreApplication<ulong>>()
            .Property(x => x.Id).HasColumnName("id");
        modelBuilder.Entity<OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreAuthorization<ulong>>()
            .Property(x => x.Id).HasColumnName("id");
        modelBuilder.Entity<OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreScope<ulong>>()
            .Property(x => x.Id).HasColumnName("id");
        modelBuilder.Entity<OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreToken<ulong>>()
            .Property(x => x.Id).HasColumnName("id");

        // --- LOGIC MỚI FIX LỖI CACHING ---
        // Lấy MethodInfo của hàm ConfigureSoftDeleteFilter ở trên
        var methodInfo = typeof(MebiCoreDbContext)
            .GetMethod(nameof(ConfigureSoftDeleteFilter), BindingFlags.Instance | BindingFlags.Public);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Chỉ áp dụng với entity có Soft Delete
            if (!typeof(IDeletionAuditedEntity).IsAssignableFrom(entityType.ClrType)) continue;

            // Gọi hàm ConfigureSoftDeleteFilter<T> thông qua Reflection
            var genericMethod = methodInfo?.MakeGenericMethod(entityType.ClrType);
            genericMethod?.Invoke(this, [modelBuilder]);
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>().HaveConversion<UtcKindOnReadConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcKindOnReadConverter>();
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(50);
        configurationBuilder.Properties<ulong>().HaveConversion<long>();
        configurationBuilder.Properties<ulong?>().HaveConversion<long?>();
    }

    public void ConfigureSoftDeleteFilter<TEntity>(ModelBuilder builder)
        where TEntity : class, IDeletionAuditedEntity
    {
        // Ở đây, "this" được compiler hiểu là Context instance runtime
        builder.Entity<TEntity>().HasQueryFilter(e =>
            e.DeletedAt == null || _ignoreSoftDeleteFilter);
    }

    public IDisposable DisableSoftDelete()
    {
        return new SoftDeleteScope(this);
    }

    private class SoftDeleteScope : IDisposable
    {
        private readonly MebiCoreDbContext _context;
        private readonly bool _originalState;

        public SoftDeleteScope(MebiCoreDbContext context)
        {
            _context = context;
            _originalState = _context._ignoreSoftDeleteFilter;

            _context._ignoreSoftDeleteFilter = true;
        }

        public void Dispose()
        {
            _context._ignoreSoftDeleteFilter = _originalState;
        }
    }

    #region System

    public DbSet<ApplicationRole> AppRoles { get; set; }
    public DbSet<ApplicationUser> AppUsers { get; set; }
    public DbSet<ApplicationUserRole> AppUserRoles { get; set; }
    public DbSet<UserGroup> UserGroups { get; set; }
    public DbSet<UserGroupMember> UserGroupMembers { get; set; }
    public DbSet<UserGroupRole> UserGroupRoles { get; set; }
    public DbSet<JwtRefreshToken> JwtRefreshTokens { get; set; }
    public DbSet<OtpToken> OtpTokens { get; set; }
    public DbSet<Setting> Settings { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<FileAttachment> FileAttachments { get; set; }
    public DbSet<Policy> Policies { get; set; }
    public DbSet<RolePolicy> RolePolicies { get; set; }
    public DbSet<UserAiPermission> UserAiPermissions { get; set; }
    public DbSet<VietnamProvince> VietnamProvinces { get; set; }
    public DbSet<VietnamWard> VietnamWards { get; set; }

    #endregion

    #region Business

    public DbSet<Project> Projects { get; set; }
    public DbSet<ProjectConfiguration> ProjectConfigurations { get; set; }
    public DbSet<ProjectProgressHistory> ProjectProgressHistories { get; set; }
    public DbSet<ProjectFinance> ProjectFinances { get; set; }
    public DbSet<ProjectContract> ProjectContracts { get; set; }
    public DbSet<ProjectPhase> ProjectPhases { get; set; }
    public DbSet<ProjectPhaseFinance> ProjectPhaseFinances { get; set; }
    public DbSet<ProjectSalesAccount> ProjectSalesAccounts { get; set; }
    public DbSet<ProjectContractValueReport> ProjectContractValueReports { get; set; }
    public DbSet<ProjectPhaseProgress> ProjectPhaseProgressReports { get; set; }
    public DbSet<ProjectCostBreakdown> ProjectCostBreakdowns { get; set; }
    public DbSet<ProjectARReport> ProjectARReports { get; set; }
    public DbSet<ProjectDocumentUploadBatch> ProjectDocumentUploadBatches { get; set; }
    public DbSet<ProjectDocument> ProjectDocuments { get; set; }
    public DbSet<ResourceRole> ResourceRoles { get; set; }
    public DbSet<ProjectResource> ProjectResources { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<ProductDocument> ProductDocuments { get; set; }
    public DbSet<ProductDocumentUploadBatch> ProductDocumentUploadBatches { get; set; }
    public DbSet<AiChatConversation> AiChatConversations { get; set; }
    public DbSet<AiChatExchange> AiChatExchanges { get; set; }
    public DbSet<AiChatExchangeImage> AiChatExchangeImages { get; set; }
    public DbSet<AiChatGeneratedFile> AiChatGeneratedFiles { get; set; }
    public DbSet<ProjectProduct> ProjectProducts { get; set; }
    public DbSet<Industry> Industries { get; set; }
    public DbSet<ProjectIndustry> ProjectIndustries { get; set; }
    public DbSet<ProductIndustry> ProductIndustries { get; set; }
    public DbSet<Partner> Partners { get; set; }
    public DbSet<PartnerContact> PartnerContacts { get; set; }
    public DbSet<PartnerIndustry> PartnerIndustries { get; set; }
    public DbSet<ProjectPartner> ProjectPartners { get; set; }
    public DbSet<ProjectContact> ProjectContacts { get; set; }
    public DbSet<ProductPartner> ProductPartners { get; set; }
    public DbSet<CompanyExpense> CompanyExpenses { get; set; }
    public DbSet<CompanyExpenseCategory> CompanyExpenseCategories { get; set; }
    public DbSet<AccountingDocumentCategory> AccountingDocumentCategories { get; set; }
    public DbSet<AccountingDocument> AccountingDocuments { get; set; }
    public DbSet<DocumentFolder> DocumentFolders { get; set; }
    public DbSet<CompanyDocument> CompanyDocuments { get; set; }
    public DbSet<DocumentSyncLog> DocumentSyncLogs { get; set; }
    public DbSet<SharePointSyncSetting> SharePointSyncSettings { get; set; }
    public DbSet<MonthlyMetricSheet> MonthlyMetricSheets { get; set; }
    public DbSet<MonthlyMetricValue> MonthlyMetricValues { get; set; }
    public DbSet<PlannedExpense> PlannedExpenses { get; set; }
    public DbSet<PaymentMilestone> PaymentMilestones { get; set; }
    public DbSet<SaasCategory> SaasCategories { get; set; }
    public DbSet<SaasSubscription> SaasSubscriptions { get; set; }
    public DbSet<SaasContract> SaasContracts { get; set; }
    public DbSet<SaasPaymentSchedule> SaasPaymentSchedules { get; set; }
    public DbSet<SaasReceipt> SaasReceipts { get; set; }
    public DbSet<HrDepartment> HrDepartments { get; set; }
    public DbSet<HrEmployee> HrEmployees { get; set; }
    public DbSet<HrSyncLog> HrSyncLogs { get; set; }
    public DbSet<CrmLead> CrmLeads { get; set; }
    public DbSet<CrmLeadIndustry> CrmLeadIndustries { get; set; }
    public DbSet<CrmOpportunity> CrmOpportunities { get; set; }
    public DbSet<CrmOpportunityStageHistory> CrmOpportunityStageHistories { get; set; }
    public DbSet<OrgUnit> OrgUnits { get; set; }
    public DbSet<AopPlan> AopPlans { get; set; }
    public DbSet<AopPlanMonth> AopPlanMonths { get; set; }
    public DbSet<AopPlanRevenue> AopPlanRevenues { get; set; }
    public DbSet<AopPlanExpense> AopPlanExpenses { get; set; }
    public DbSet<AopPlanDocument> AopPlanDocuments { get; set; }
    public DbSet<AopDocumentUploadBatch> AopDocumentUploadBatches { get; set; }

    #endregion
}
