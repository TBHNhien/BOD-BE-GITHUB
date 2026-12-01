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
        public const string Read = "Project.Read";
        public const string ReadAll = "Project.ReadAll";
        public const string Create = "Project.Create";
        public const string Update = "Project.Update";
        public const string Delete = "Project.Delete";
    }

    public static class CompanyExpense
    {
        public const string Read = "CompanyExpense.Read";
        public const string ReadAll = "CompanyExpense.ReadAll";
        public const string Create = "CompanyExpense.Create";
        public const string Update = "CompanyExpense.Update";
        public const string Delete = "CompanyExpense.Delete";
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
        public const string Update = "CrmCustomer.Update";
    }

    public static class CrmAnalytics
    {
        public const string FunnelRead = "CrmAnalytics.FunnelRead";
    }

    #endregion

    #region Helper Methods

    public static List<PermissionDefinition> GetAll()
    {
        return
        [
            new(Role.Read, "Xem vai trò", "Role"),
            new(Role.ReadAll, "Xem danh sách vai trò", "Role"),
            new(Role.Create, "Tạo vai trò", "Role"),
            new(Role.Update, "Cập nhật vai trò", "Role"),
            new(Role.Delete, "Xóa vai trò", "Role"),

            new(User.Read, "Xem người dùng", "User"),
            new(User.ReadAll, "Xem danh sách người dùng", "User"),
            new(User.Create, "Tạo người dùng", "User"),
            new(User.Update, "Cập nhật người dùng", "User"),
            new(User.Delete, "Xóa người dùng", "User"),

            new(UserGroup.Read, "Xem nhóm người dùng", "UserGroup"),
            new(UserGroup.ReadAll, "Xem danh sách nhóm người dùng", "UserGroup"),
            new(UserGroup.Create, "Tạo nhóm người dùng", "UserGroup"),
            new(UserGroup.Update, "Cập nhật nhóm người dùng", "UserGroup"),
            new(UserGroup.Delete, "Xóa nhóm người dùng", "UserGroup"),

            new(AuditLog.Read, "Xem nhật ký hệ thống", "AuditLog"),
            new(AuditLog.ReadAll, "Xem danh sách nhật ký hệ thống", "AuditLog"),

            new(Setting.Read, "Xem cấu hình hệ thống", "Setting"),
            new(Setting.Update, "Cập nhật cấu hình hệ thống", "Setting"),

            new(Product.Read, "Xem sản phẩm", "Product"),
            new(Product.ReadAll, "Xem danh sách sản phẩm", "Product"),
            new(Product.Create, "Tạo sản phẩm", "Product"),
            new(Product.Update, "Cập nhật sản phẩm", "Product"),
            new(Product.Delete, "Xóa sản phẩm", "Product"),

            new(Project.Read, "Xem dự án", "Project"),
            new(Project.ReadAll, "Xem danh sách dự án", "Project"),
            new(Project.Create, "Tạo dự án", "Project"),
            new(Project.Update, "Cập nhật dự án", "Project"),
            new(Project.Delete, "Xóa dự án", "Project"),

            new(CompanyExpense.Read, "Xem chi tiết chi phí doanh nghiệp", "CompanyExpense"),
            new(CompanyExpense.ReadAll, "Xem danh sách và tổng hợp chi phí doanh nghiệp", "CompanyExpense"),
            new(CompanyExpense.Create, "Nhập chi phí doanh nghiệp", "CompanyExpense"),
            new(CompanyExpense.Update, "Cập nhật chi phí doanh nghiệp", "CompanyExpense"),
            new(CompanyExpense.Delete, "Xóa chi phí doanh nghiệp", "CompanyExpense"),

            new(Industry.Read, "Xem lĩnh vực", "Industry"),
            new(Industry.ReadAll, "Xem danh sách lĩnh vực", "Industry"),
            new(Industry.Create, "Tạo lĩnh vực", "Industry"),
            new(Industry.Update, "Cập nhật lĩnh vực", "Industry"),
            new(Industry.Delete, "Xóa lĩnh vực", "Industry"),

            new(Partner.Read, "Xem đối tác", "Partner"),
            new(Partner.ReadAll, "Xem danh sách đối tác", "Partner"),
            new(Partner.Create, "Tạo đối tác", "Partner"),
            new(Partner.Update, "Cập nhật đối tác", "Partner"),
            new(Partner.Delete, "Xóa đối tác", "Partner"),
   

            new(Dashboard.ExecutiveRead, "Xem tổng quan Dashboard", "Dashboard"),

            new(Hr.Read, "Xem dữ liệu nhân sự đồng bộ", "Hr"),
            new(Hr.Sync, "Đồng bộ dữ liệu nhân sự từ HR System", "Hr"),

            new(CrmLead.Read, "Xem chi tiết Lead CRM", "CrmLead"),
            new(CrmLead.ReadAll, "Xem danh sách Lead CRM", "CrmLead"),
            new(CrmLead.Create, "Tạo mới Lead CRM", "CrmLead"),
            new(CrmLead.Update, "Cập nhật Lead CRM", "CrmLead"),
            new(CrmLead.Delete, "Xóa Lead CRM", "CrmLead"),
            new(CrmLead.Convert, "Chuyển đổi Lead sang Cơ hội", "CrmLead"),

            new(CrmOpportunity.Read, "Xem chi tiết Cơ hội CRM", "CrmOpportunity"),
            new(CrmOpportunity.ReadAll, "Xem danh sách & Pipeline Cơ hội CRM", "CrmOpportunity"),
            new(CrmOpportunity.Create, "Tạo mới Cơ hội CRM", "CrmOpportunity"),
            new(CrmOpportunity.Update, "Cập nhật Cơ hội CRM", "CrmOpportunity"),
            new(CrmOpportunity.Delete, "Xóa Cơ hội CRM", "CrmOpportunity"),
            new(CrmOpportunity.Close, "Chốt thắng/thất bại Cơ hội CRM", "CrmOpportunity"),

            new(CrmCustomer.Read, "Xem hồ sơ Khách hàng 360", "CrmCustomer"),
            new(CrmCustomer.ReadAll, "Xem danh mục Khách hàng", "CrmCustomer"),
            new(CrmCustomer.Update, "Cập nhật thông tin Khách hàng", "CrmCustomer"),

            new(CrmAnalytics.FunnelRead, "Xem phân tích phễu CRM Funnel", "CrmAnalytics")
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
/// DTO chứa thông tin Permission để seed database
/// </summary>
public record PermissionDefinition(string Code, string Name, string Module);
