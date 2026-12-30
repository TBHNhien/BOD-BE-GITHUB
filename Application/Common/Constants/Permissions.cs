using Domain.Enums;

namespace Application.Common.Constants;

/// <summary>
/// Define all Permissions/ApiRoutes in the system
/// Use with [Authorize(ApiRoute = Permissions.User.Read)]
///
/// Naming Convention: {Module}.{Action}
/// </summary>
public static class Permissions
{
    #region System

    public static class Role
    {
        public const string Read = "Role.Read";
        public const string ReadAll = "Role.ReadAll";
        public const string Create = "Role.Create";
        public const string Update = "Role.Update";
        public const string Delete = "Role.Delete";

        public static readonly string[] Manage =
        [
            Read,
            ReadAll,
            Create,
            Update,
            Delete
        ];
    }

    public static class User
    {
        public const string Read = "User.Read";
        public const string ReadAll = "User.ReadAll";
        public const string Create = "User.Create";
        public const string Update = "User.Update";
        public const string Delete = "User.Delete";

        public static readonly string[] Manage =
        [
            Read,
            ReadAll,
            Create,
            Update,
            Delete
        ];
    }

    public static class UserGroup
    {
        public const string Read = "UserGroup.Read";
        public const string ReadAll = "UserGroup.ReadAll";
        public const string Create = "UserGroup.Create";
        public const string Update = "UserGroup.Update";
        public const string Delete = "UserGroup.Delete";

        public static readonly string[] Manage =
        [
            Read,
            ReadAll,
            Create,
            Update,
            Delete
        ];
    }

    public static class AuditLog
    {
        public const string Read = "AuditLog.Read";
        public const string ReadAll = "AuditLog.ReadAll";

        public static readonly string[] Manage =
        [
            Read,
            ReadAll
        ];
    }

    public static class Setting
    {
        public const string Read = "Setting.Read";
        public const string Update = "Setting.Update";

        public static readonly string[] Manage =
        [
            Read,
            Update
        ];
    }

    #endregion

    #region Business

    public static class Product
    {
        public const string Read = "Product.Read";
        public const string ReadAll = "Product.ReadAll";
        public const string Create = "Product.Create";
        public const string Update = "Product.Update";
        public const string Delete = "Product.Delete";

        public static readonly string[] Manage =
        [
            Read,
            ReadAll,
            Create,
            Update,
            Delete
        ];
    }

    public static class Project
    {
        public const string DocumentConfirm = "Project.DocumentConfirm";
        public const string DocumentCorrect = "Project.DocumentCorrect";
        public const string FinanceUpdate = "Project.FinanceUpdate";
        public const string Read = "Project.Read";
        public const string ReadAll = "Project.ReadAll";
        public const string Create = "Project.Create";
        public const string Update = "Project.Update";
        public const string Delete = "Project.Delete";
    }

    public static class ResourceRole
    {
        public const string Read = "ResourceRole.Read";
        public const string ReadAll = "ResourceRole.ReadAll";
        public const string Create = "ResourceRole.Create";
        public const string Update = "ResourceRole.Update";
        public const string Delete = "ResourceRole.Delete";
    }

    public static class CompanyExpense
    {
        public const string Read = "CompanyExpense.Read";
        public const string ReadAll = "CompanyExpense.ReadAll";
        public const string Create = "CompanyExpense.Create";
        public const string Update = "CompanyExpense.Update";
        public const string Delete = "CompanyExpense.Delete";
    }

    public static class CompanyExpenseCategory
    {
        public const string Read = "CompanyExpenseCategory.Read";
        public const string ReadAll = "CompanyExpenseCategory.ReadAll";
        public const string Create = "CompanyExpenseCategory.Create";
        public const string Update = "CompanyExpenseCategory.Update";
        public const string Delete = "CompanyExpenseCategory.Delete";
    }

    public static class AccountingDocument
    {
        public const string ReadAll = "AccountingDocument.ReadAll";
        public const string Create = "AccountingDocument.Create";
        public const string Update = "AccountingDocument.Update";
        public const string Delete = "AccountingDocument.Delete";
    }

    public static class DocumentFolder
    {
        public const string Read = "DocumentFolder.Read";
        public const string ReadAll = "DocumentFolder.ReadAll";
        public const string Create = "DocumentFolder.Create";
        public const string Update = "DocumentFolder.Update";
        public const string Delete = "DocumentFolder.Delete";
    }

    public static class Document
    {
        public const string Read = "Document.Read";
        public const string ReadAll = "Document.ReadAll";
        public const string Create = "Document.Create";
        public const string Update = "Document.Update";
        public const string Delete = "Document.Delete";
        public const string Sync = "Document.Sync";
    }

    /// <summary>Manual monthly figures (finance, accounting, HR, SaaS cost) that feed the executive dashboards.</summary>
    public static class MonthlyMetric
    {
        public const string ReadAll = "MonthlyMetric.ReadAll";
        public const string Update = "MonthlyMetric.Update";
    }

    public static class PlannedExpense
    {
        public const string ReadAll = "PlannedExpense.ReadAll";
        public const string Create = "PlannedExpense.Create";
        public const string Update = "PlannedExpense.Update";
        public const string Delete = "PlannedExpense.Delete";
    }

    public static class PaymentMilestone
    {
        public const string ReadAll = "PaymentMilestone.ReadAll";
        public const string Create = "PaymentMilestone.Create";
        public const string Update = "PaymentMilestone.Update";
        public const string Delete = "PaymentMilestone.Delete";
    }

    public static class SaasCategory
    {
        public const string Read = "SaasCategory.Read";
        public const string ReadAll = "SaasCategory.ReadAll";
        public const string Create = "SaasCategory.Create";
        public const string Update = "SaasCategory.Update";
        public const string Delete = "SaasCategory.Delete";
    }

    public static class SaasSubscription
    {
        public const string ReadAll = "SaasSubscription.ReadAll";
        public const string Create = "SaasSubscription.Create";
        public const string Update = "SaasSubscription.Update";
        public const string Delete = "SaasSubscription.Delete";
    }

    public static class Industry
    {
        public const string Read = "Industry.Read";
        public const string ReadAll = "Industry.ReadAll";
        public const string Create = "Industry.Create";
        public const string Update = "Industry.Update";
        public const string Delete = "Industry.Delete";
    }

    public static class Partner
    {
        public const string Read = "Partner.Read";
        public const string ReadAll = "Partner.ReadAll";
        public const string Create = "Partner.Create";
        public const string Update = "Partner.Update";
        public const string Delete = "Partner.Delete";
    }

    public static class Dashboard
    {
        public const string ExecutiveRead = "Dashboard.ExecutiveRead";
    }

    public static class Aop
    {
        public const string ReportRead = "Aop.ReportRead";
        public const string Read = "Aop.Read";
        public const string Update = "Aop.Update";
    }

    public static class Ai
    {
        public const string Chat = "Ai.Chat";
        public const string SendEmail = "Ai.SendEmail";
        public const string ReadCompanyDocument = "Ai.ReadCompanyDocument";
        public const string ReadProjectContract = "Ai.ReadProjectContract";
        public const string ReadProjectDelivery = "Ai.ReadProjectDelivery";
        public const string ReadAllProjects = "Ai.ReadAllProjects";
        public const string ReadAccountingDocument = "Ai.ReadAccountingDocument";

        public static readonly IReadOnlySet<string> UserPermissionCodes = new HashSet<string>(StringComparer.Ordinal)
        {
            SendEmail,
            ReadCompanyDocument,
            ReadProjectContract,
            ReadProjectDelivery,
            ReadAllProjects,
            ReadAccountingDocument
        };

        public static List<PermissionDefinition> GetUserPermissions() =>
        [
            new(ReadCompanyDocument, "AI đọc Kho Tài Liệu Công Ty", "Ai", "Allow AI to read company documents", "Trợ lý AI", "AI assistant", 115),
            new(ReadProjectContract, "AI đọc Hợp đồng & Phụ lục dự án", "Ai", "Allow AI to read project contracts and addenda", "Trợ lý AI", "AI assistant", 115),
            new(ReadProjectDelivery, "AI đọc SoW & Biên bản nghiệm thu dự án", "Ai", "Allow AI to read project SoW and acceptance documents", "Trợ lý AI", "AI assistant", 115),
            new(ReadAllProjects, "AI đọc tài liệu tất cả dự án", "Ai", "Allow AI to read documents across all projects", "Trợ lý AI", "AI assistant", 115),
            new(ReadAccountingDocument, "AI đọc Hồ sơ kế toán", "Ai", "Allow AI to read accounting documents", "Trợ lý AI", "AI assistant", 115),
            new(SendEmail, "AI gửi email", "Ai", "Allow AI to send emails", "Trợ lý AI", "AI assistant", 115)
        ];
    }

    public static class Hr
    {
        public const string Read = "Hr.Read";
        public const string Sync = "Hr.Sync";

        public static readonly string[] Manage =
        [
            Read,
            Sync
        ];
    }

    public static class CrmLead
    {
        public const string Read = "CrmLead.Read";
        public const string ReadAll = "CrmLead.ReadAll";
        public const string Create = "CrmLead.Create";
        public const string Update = "CrmLead.Update";
        public const string Delete = "CrmLead.Delete";
        public const string Convert = "CrmLead.Convert";
    }

    public static class CrmOpportunity
    {
        public const string Read = "CrmOpportunity.Read";
        public const string ReadAll = "CrmOpportunity.ReadAll";
        public const string Create = "CrmOpportunity.Create";
        public const string Update = "CrmOpportunity.Update";
        public const string Delete = "CrmOpportunity.Delete";
        public const string Close = "CrmOpportunity.Close";
    }

    public static class CrmCustomer
    {
        public const string Read = "CrmCustomer.Read";
        public const string ReadAll = "CrmCustomer.ReadAll";
        public const string Create = "CrmCustomer.Create";
        public const string Update = "CrmCustomer.Update";
    }

    public static class CrmAnalytics
    {
        public const string FunnelRead = "CrmAnalytics.FunnelRead";
    }

    public static class OrgUnit
    {
        public const string Read = "OrgUnit.Read";
        public const string Create = "OrgUnit.Create";
        public const string Update = "OrgUnit.Update";
        public const string Delete = "OrgUnit.Delete";

        public static readonly string[] Manage =
        [
            Read,
            Create,
            Update,
            Delete
        ];
    }

    public static class DigitalTransformationRevenue
    {
        public const string Read = "DigitalTransformationRevenue.Read";
        public const string Create = "DigitalTransformationRevenue.Create";
        public const string Update = "DigitalTransformationRevenue.Update";
        public const string Delete = "DigitalTransformationRevenue.Delete";

        public static readonly string[] Manage =
        [
            Read,
            Create,
            Update,
            Delete
        ];
    }

    #endregion

    #region Helper Methods

    public static List<PermissionDefinition> GetAll()
    {
        // Keep module labels and display order in the backend permission catalog.
        static PermissionDefinition Define(string code, string name, string nameEn, string module)
        {
            var (moduleName, moduleNameEn, moduleOrder) = module switch
            {
                "Role" => ("Vai trò", "Roles", 10),
                "User" => ("Người dùng", "Users", 20),
                "UserGroup" => ("Nhóm người dùng", "User groups", 30),
                "AuditLog" => ("Nhật ký hệ thống", "Audit logs", 40),
                "Setting" => ("Cấu hình hệ thống", "System settings", 50),
                "Product" => ("Sản phẩm", "Products", 60),
                "Project" => ("Dự án", "Projects", 70),
                "ResourceRole" => ("Cấu hình chi phí nhân sự", "Resource roles", 75),
                "CompanyExpense" => ("Chi phí doanh nghiệp", "Company expenses", 80),
                "CompanyExpenseCategory" => ("Nhóm chi phí", "Expense categories", 85),
                "AccountingDocument" => ("Hồ sơ kế toán", "Accounting documents", 195),
                "DocumentFolder" => ("Thư mục tài liệu", "Document folders", 200),
                "Document" => ("Tài liệu", "Documents", 205),
                "MonthlyMetric" => ("Số liệu nhập theo tháng", "Monthly figures", 86),
                "PlannedExpense" => ("Dự chi", "Planned expenses", 87),
                "PaymentMilestone" => ("Lịch thu tiền", "Payment milestones", 88),
                "SaasSubscription" => ("Thuê bao SaaS", "SaaS subscriptions", 89),
                "SaasCategory" => ("Danh mục SaaS", "SaaS categories", 190),
                "Industry" => ("Lĩnh vực", "Industries", 90),
                "Partner" => ("Đối tác", "Partners", 100),
                "Dashboard" => ("Tổng quan", "Dashboard", 110),
                "Aop" => ("Kế hoạch AOP", "Annual operating plan (AOP)", 112),
                "Ai" => ("Trợ lý AI", "AI assistant", 115),
                "Hr" => ("Nhân sự", "Human resources", 120),
                "CrmLead" => ("Lead CRM", "CRM leads", 130),
                "CrmOpportunity" => ("Cơ hội CRM", "CRM opportunities", 140),
                "CrmCustomer" => ("Khách hàng CRM", "CRM customers", 150),
                "CrmAnalytics" => ("Phân tích CRM", "CRM analytics", 160),
                "OrgUnit" => ("Sơ đồ tổ chức", "Organization chart", 170),
                "DigitalTransformationRevenue" => ("Doanh thu chuyển đổi số", "Digital transformation revenue", 180),
                _ => throw new InvalidOperationException($"Missing permission module metadata: {module}")
            };

            return new(code, name, module, nameEn, moduleName, moduleNameEn, moduleOrder);
        }

        return
        [
            Define(Role.Read, "Xem vai trò", "View role", "Role"),
            Define(Role.ReadAll, "Xem danh sách vai trò", "View roles", "Role"),
            Define(Role.Create, "Tạo vai trò", "Create role", "Role"),
            Define(Role.Update, "Cập nhật vai trò", "Update role", "Role"),
            Define(Role.Delete, "Xóa vai trò", "Delete role", "Role"),

            Define(User.Read, "Xem người dùng", "View user", "User"),
            Define(User.ReadAll, "Xem danh sách người dùng", "View users", "User"),
            Define(User.Create, "Tạo người dùng", "Create user", "User"),
            Define(User.Update, "Cập nhật người dùng", "Update user", "User"),
            Define(User.Delete, "Xóa người dùng", "Delete user", "User"),

            Define(UserGroup.Read, "Xem nhóm người dùng", "View user group", "UserGroup"),
            Define(UserGroup.ReadAll, "Xem danh sách nhóm người dùng", "View user groups", "UserGroup"),
            Define(UserGroup.Create, "Tạo nhóm người dùng", "Create user group", "UserGroup"),
            Define(UserGroup.Update, "Cập nhật nhóm người dùng", "Update user group", "UserGroup"),
            Define(UserGroup.Delete, "Xóa nhóm người dùng", "Delete user group", "UserGroup"),

            Define(AuditLog.Read, "Xem nhật ký hệ thống", "View audit log", "AuditLog"),
            Define(AuditLog.ReadAll, "Xem danh sách nhật ký hệ thống", "View audit logs", "AuditLog"),

            Define(Setting.Read, "Xem cấu hình hệ thống", "View system settings", "Setting"),
            Define(Setting.Update, "Cập nhật cấu hình hệ thống", "Update system settings", "Setting"),

            Define(Product.Read, "Xem sản phẩm", "View product", "Product"),
            Define(Product.ReadAll, "Xem danh sách sản phẩm", "View products", "Product"),
            Define(Product.Create, "Tạo sản phẩm", "Create product", "Product"),
            Define(Product.Update, "Cập nhật sản phẩm", "Update product", "Product"),
            Define(Product.Delete, "Xóa sản phẩm", "Delete product", "Product"),

            Define(Project.Read, "Xem dự án", "View project", "Project"),
            Define(Project.DocumentConfirm, "Xác nhận hồ sơ và nghiệm thu dự án", "Confirm project documents and acceptance", "Project"),
            Define(Project.DocumentCorrect, "Điều chỉnh hồ sơ đã xác nhận", "Correct confirmed project documents", "Project"),
            Define(Project.FinanceUpdate, "Cập nhật số liệu tài chính dự án", "Update project finance", "Project"),
            Define(Project.ReadAll, "Xem danh sách dự án", "View projects", "Project"),
            Define(Project.Create, "Tạo dự án", "Create project", "Project"),
            Define(Project.Update, "Cập nhật dự án", "Update project", "Project"),
            Define(Project.Delete, "Xóa dự án", "Delete project", "Project"),

            Define(ResourceRole.Read, "Xem cấu hình chi phí vai trò nhân sự", "View resource role", "ResourceRole"),
            Define(ResourceRole.ReadAll, "Xem danh sách cấu hình chi phí vai trò nhân sự", "View resource roles", "ResourceRole"),
            Define(ResourceRole.Create, "Tạo vai trò nhân sự", "Create resource role", "ResourceRole"),
            Define(ResourceRole.Update, "Cập nhật vai trò và chi phí nhân sự", "Update resource role", "ResourceRole"),
            Define(ResourceRole.Delete, "Xóa vai trò nhân sự", "Delete resource role", "ResourceRole"),

            Define(CompanyExpense.Read, "Xem chi tiết chi phí doanh nghiệp", "View company expense", "CompanyExpense"),
            Define(CompanyExpense.ReadAll, "Xem danh sách và tổng hợp chi phí doanh nghiệp", "View company expenses and summaries", "CompanyExpense"),
            Define(CompanyExpense.Create, "Nhập chi phí doanh nghiệp", "Enter company expense", "CompanyExpense"),
            Define(CompanyExpense.Update, "Cập nhật chi phí doanh nghiệp", "Update company expense", "CompanyExpense"),
            Define(CompanyExpense.Delete, "Xóa chi phí doanh nghiệp", "Delete company expense", "CompanyExpense"),

            Define(CompanyExpenseCategory.Read, "Xem nhóm chi phí", "View expense category", "CompanyExpenseCategory"),
            Define(CompanyExpenseCategory.ReadAll, "Xem danh sách nhóm chi phí", "View expense categories", "CompanyExpenseCategory"),
            Define(CompanyExpenseCategory.Create, "Tạo nhóm chi phí", "Create expense category", "CompanyExpenseCategory"),
            Define(CompanyExpenseCategory.Update, "Cập nhật nhóm chi phí", "Update expense category", "CompanyExpenseCategory"),
            Define(CompanyExpenseCategory.Delete, "Xóa nhóm chi phí", "Delete expense category", "CompanyExpenseCategory"),

            Define(AccountingDocument.ReadAll, "Xem danh sách hồ sơ kế toán", "View accounting documents", "AccountingDocument"),
            Define(AccountingDocument.Create, "Tạo hồ sơ và danh mục kế toán", "Create accounting documents and categories", "AccountingDocument"),
            Define(AccountingDocument.Update, "Cập nhật hồ sơ và danh mục kế toán", "Update accounting documents and categories", "AccountingDocument"),
            Define(AccountingDocument.Delete, "Xóa hồ sơ và danh mục kế toán", "Delete accounting documents and categories", "AccountingDocument"),

            Define(DocumentFolder.Read, "Xem chi tiết thư mục tài liệu", "View document folder", "DocumentFolder"),
            Define(DocumentFolder.ReadAll, "Xem cây và danh sách thư mục tài liệu", "View document folders", "DocumentFolder"),
            Define(DocumentFolder.Create, "Tạo thư mục tài liệu", "Create document folder", "DocumentFolder"),
            Define(DocumentFolder.Update, "Cập nhật thư mục tài liệu", "Update document folder", "DocumentFolder"),
            Define(DocumentFolder.Delete, "Xóa thư mục tài liệu", "Delete document folder", "DocumentFolder"),

            Define(Document.Read, "Xem chi tiết và tải tài liệu", "View and download document", "Document"),
            Define(Document.ReadAll, "Xem danh sách tài liệu", "View documents", "Document"),
            Define(Document.Create, "Tạo và tải lên tài liệu", "Create and upload document", "Document"),
            Define(Document.Update, "Cập nhật tài liệu", "Update document", "Document"),
            Define(Document.Delete, "Xóa tài liệu", "Delete document", "Document"),
            Define(Document.Sync, "Đồng bộ tài liệu từ SharePoint", "Synchronize documents from SharePoint", "Document"),

            Define(MonthlyMetric.ReadAll, "Xem số liệu nhập theo tháng", "View monthly figures", "MonthlyMetric"),
            Define(MonthlyMetric.Update, "Nhập và cập nhật số liệu theo tháng", "Enter and update monthly figures", "MonthlyMetric"),

            Define(PlannedExpense.ReadAll, "Xem danh sách dự chi", "View planned expenses", "PlannedExpense"),
            Define(PlannedExpense.Create, "Tạo khoản dự chi", "Create planned expense", "PlannedExpense"),
            Define(PlannedExpense.Update, "Cập nhật khoản dự chi", "Update planned expense", "PlannedExpense"),
            Define(PlannedExpense.Delete, "Xóa khoản dự chi", "Delete planned expense", "PlannedExpense"),

            Define(PaymentMilestone.ReadAll, "Xem lịch thu tiền", "View payment milestones", "PaymentMilestone"),
            Define(PaymentMilestone.Create, "Tạo đợt thu tiền", "Create payment milestone", "PaymentMilestone"),
            Define(PaymentMilestone.Update, "Cập nhật đợt thu tiền", "Update payment milestone", "PaymentMilestone"),
            Define(PaymentMilestone.Delete, "Xóa đợt thu tiền", "Delete payment milestone", "PaymentMilestone"),

            Define(SaasCategory.Read, "Xem danh mục SaaS", "View SaaS category", "SaasCategory"),
            Define(SaasCategory.ReadAll, "Xem danh sách danh mục SaaS", "View SaaS categories", "SaasCategory"),
            Define(SaasCategory.Create, "Tạo danh mục SaaS", "Create SaaS category", "SaasCategory"),
            Define(SaasCategory.Update, "Cập nhật danh mục SaaS", "Update SaaS category", "SaasCategory"),
            Define(SaasCategory.Delete, "Xóa danh mục SaaS", "Delete SaaS category", "SaasCategory"),

            Define(SaasSubscription.ReadAll, "Xem thuê bao SaaS", "View SaaS subscriptions", "SaasSubscription"),
            Define(SaasSubscription.Create, "Tạo thuê bao SaaS", "Create SaaS subscription", "SaasSubscription"),
            Define(SaasSubscription.Update, "Cập nhật thuê bao SaaS", "Update SaaS subscription", "SaasSubscription"),
            Define(SaasSubscription.Delete, "Xóa thuê bao SaaS", "Delete SaaS subscription", "SaasSubscription"),

            Define(Industry.Read, "Xem lĩnh vực", "View industry", "Industry"),
            Define(Industry.ReadAll, "Xem danh sách lĩnh vực", "View industries", "Industry"),
            Define(Industry.Create, "Tạo lĩnh vực", "Create industry", "Industry"),
            Define(Industry.Update, "Cập nhật lĩnh vực", "Update industry", "Industry"),
            Define(Industry.Delete, "Xóa lĩnh vực", "Delete industry", "Industry"),

            Define(Partner.Read, "Xem đối tác", "View partner", "Partner"),
            Define(Partner.ReadAll, "Xem danh sách đối tác", "View partners", "Partner"),
            Define(Partner.Create, "Tạo đối tác", "Create partner", "Partner"),
            Define(Partner.Update, "Cập nhật đối tác", "Update partner", "Partner"),
            Define(Partner.Delete, "Xóa đối tác", "Delete partner", "Partner"),
   

            Define(Dashboard.ExecutiveRead, "Xem tổng quan Dashboard", "View dashboard overview", "Dashboard"),
            Define(Aop.ReportRead, "Xem báo cáo kế hoạch AOP", "View AOP report", "Aop"),
            Define(Aop.Read, "Xem kế hoạch AOP và danh mục nhập liệu", "View AOP plan and lookups", "Aop"),
            Define(Aop.Update, "Cập nhật kế hoạch và hồ sơ AOP", "Update AOP plan and documents", "Aop"),
            Define(Ai.Chat, "Chat với trợ lý AI", "Chat with the AI assistant", "Ai"),

            Define(Hr.Read, "Xem dữ liệu nhân sự đồng bộ", "View synchronized HR data", "Hr"),
            Define(Hr.Sync, "Đồng bộ dữ liệu nhân sự từ HR System", "Synchronize data from HR System", "Hr"),

            Define(CrmLead.Read, "Xem chi tiết Lead CRM", "View CRM lead", "CrmLead"),
            Define(CrmLead.ReadAll, "Xem danh sách Lead CRM", "View CRM leads", "CrmLead"),
            Define(CrmLead.Create, "Tạo mới Lead CRM", "Create CRM lead", "CrmLead"),
            Define(CrmLead.Update, "Cập nhật Lead CRM", "Update CRM lead", "CrmLead"),
            Define(CrmLead.Delete, "Xóa Lead CRM", "Delete CRM lead", "CrmLead"),
            Define(CrmLead.Convert, "Chuyển đổi Lead sang Cơ hội", "Convert lead to opportunity", "CrmLead"),

            Define(CrmOpportunity.Read, "Xem chi tiết Cơ hội CRM", "View CRM opportunity", "CrmOpportunity"),
            Define(CrmOpportunity.ReadAll, "Xem danh sách & Pipeline Cơ hội CRM", "View CRM opportunities and pipeline", "CrmOpportunity"),
            Define(CrmOpportunity.Create, "Tạo mới Cơ hội CRM", "Create CRM opportunity", "CrmOpportunity"),
            Define(CrmOpportunity.Update, "Cập nhật Cơ hội CRM", "Update CRM opportunity", "CrmOpportunity"),
            Define(CrmOpportunity.Delete, "Xóa Cơ hội CRM", "Delete CRM opportunity", "CrmOpportunity"),
            Define(CrmOpportunity.Close, "Chốt thắng/thất bại Cơ hội CRM", "Close opportunity as won or lost", "CrmOpportunity"),

            Define(CrmCustomer.Read, "Xem hồ sơ Khách hàng 360", "View customer profile", "CrmCustomer"),
            Define(CrmCustomer.ReadAll, "Xem danh mục Khách hàng", "View customers", "CrmCustomer"),
            Define(CrmCustomer.Create, "Tạo mới Khách hàng CRM", "Create CRM customer", "CrmCustomer"),
            Define(CrmCustomer.Update, "Cập nhật thông tin Khách hàng", "Update customer profile", "CrmCustomer"),

            Define(CrmAnalytics.FunnelRead, "Xem phân tích phễu CRM Funnel", "View CRM funnel analytics", "CrmAnalytics"),

            Define(OrgUnit.Read, "Xem sơ đồ tổ chức và cơ cấu phòng ban", "View organization chart and department breakdown", "OrgUnit"),
            Define(OrgUnit.Create, "Tạo mới đơn vị trong sơ đồ tổ chức", "Create organization unit", "OrgUnit"),
            Define(OrgUnit.Update, "Cập nhật đơn vị và nhân sự sơ đồ tổ chức", "Update organization unit and headcount", "OrgUnit"),
            Define(OrgUnit.Delete, "Xóa đơn vị trong sơ đồ tổ chức", "Delete organization unit", "OrgUnit"),

            Define(DigitalTransformationRevenue.Read, "Xem doanh thu chuyển đổi số theo tỉnh", "View digital transformation revenue by province", "DigitalTransformationRevenue"),
            Define(DigitalTransformationRevenue.Create, "Tạo mới doanh thu chuyển đổi số", "Create digital transformation revenue", "DigitalTransformationRevenue"),
            Define(DigitalTransformationRevenue.Update, "Cập nhật doanh thu chuyển đổi số", "Update digital transformation revenue", "DigitalTransformationRevenue"),
            Define(DigitalTransformationRevenue.Delete, "Xóa doanh thu chuyển đổi số", "Delete digital transformation revenue", "DigitalTransformationRevenue")
        ];
    }

    #endregion

    #region Matrix

    public static class RolePermissionMatrix
    {
        public static readonly Dictionary<AppRoleEnum, string[]> Matrix = new()
        {
            {
                AppRoleEnum.SuperAdministrator,
                GetAll()
                    .Select(p => p.Code)
                    .ToArray()
            }
        };
    }

    #endregion
}

/// <summary>
/// Backend catalog used to seed policies and supply display metadata to the API.
/// </summary>
public record PermissionDefinition(
    string Code,
    string Name,
    string Module,
    string NameEn,
    string ModuleName,
    string ModuleNameEn,
    int ModuleOrder);
