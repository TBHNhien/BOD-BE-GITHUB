using MassTransit.Caching.Internals;
using Microsoft.AspNetCore.Http;

namespace Application.Common.Constants;

public class ApiEndPointConstants
{
    public const string RootEndPoint = "/api";
    public const string ApiVersion = "/v1";
    public const string ApiEndpoint = RootEndPoint + ApiVersion;

    public static class ChatBox
    {
        public const string ChatBoxEndpoint = ApiEndpoint + "/chat-box";
        public const string GetListInboxEndpoint = ChatBoxEndpoint + "/conversations";
        public const string GetInboxDetailEndpoint = ChatBoxEndpoint + "/conversations/{id}/messages";
        public const string ReplyEndpoint = ChatBoxEndpoint + "/reply";
        public const string MarkReadEndpoint = ChatBoxEndpoint + "/{id}/mark-read";
        public const string ToggleAiEndpoint = ChatBoxEndpoint + "/{id}/toggle-ai";
    }
    public static class Authentication
    {
        public const string AuthEndPoint = ApiEndpoint + "/auth";
        public const string LoginEndPoint = AuthEndPoint + "/login";
        public const string RegisterEndPoint = AuthEndPoint + "/register";
        public const string RefreshTokenEndPoint = AuthEndPoint + "/refresh-token";
        public const string SocialLoginEndPoint = AuthEndPoint + "/social-login";
        public const string LogoutEndPoint = AuthEndPoint + "/logout";
        public const string CallCenterWidgetTokenEndPoint = AuthEndPoint + "/call-center/token";
    }

    public static class User
    {
        public const string UsersEndPoint = ApiEndpoint + "/users";
    }

    public static class Role
    {
        public const string RolesEndPoint = ApiEndpoint + "/roles";
    }

    public static class Employee
    {
        public const string EmployeesEndPoint = ApiEndpoint + "/employees";
        public const string EmployeeEndPoint = EmployeesEndPoint + "/{id}";
        public const string EmployeeIdEndPoint = EmployeesEndPoint + "/{employeeId}";
        public const string ExportEmployeesEndPoint = EmployeesEndPoint + "/export";
        public const string CompanyAssetsByEmployeeEndPoint = EmployeeIdEndPoint + "/company-assets";
        public const string ProjectsByEmployeeEndPoint = EmployeeIdEndPoint + "/projects";
        public const string EmployeeOvertimeRequestsEndPoint = EmployeeIdEndPoint + "/overtime-request";
        public const string EmployeeBenefitDeductionsEndPoint = EmployeeIdEndPoint + "/benefit-deductions";
        public const string EmployeeAttendancesEndPoint = EmployeeIdEndPoint + "/attendances";
        public const string EmployeeProcessTasksEndPoint = EmployeesEndPoint + "/my/process-task";
        public const string EmployeeProcessTasksOverviewEndPoint = EmployeeProcessTasksEndPoint + "/overview";
        public const string EmployeePayrollsEndPoint = EmployeeIdEndPoint + "/payrolls";
        public const string EmployeePayrollDetailEndPoint = EmployeePayrollsEndPoint + "/{payrollId}";
        public const string EmployeeAttendanceDetailEndPoint = EmployeeAttendancesEndPoint + "/{attendanceId}";
        public const string ExportListEmployeesEndPoint = EmployeesEndPoint + "/list-export";
        public const string ExportEmployeePayrollEndPoint = EmployeePayrollsEndPoint + "/export-list";
        public const string ExportDetailedPayrollEndPoint = EmployeePayrollDetailEndPoint + "/export-detail";
        public const string EmployeeWorkRequestsEndPoint = EmployeeIdEndPoint + "/work-request";
        public const string EmployeeWorkRequestDetailEndPoint = EmployeeWorkRequestsEndPoint + "/{workRequestId}";
        public const string EmployeeGetList = EmployeesEndPoint + "/email";
        public const string EmployeeConfirmPayrollEndPoint = EmployeePayrollsEndPoint + "/{payrollId}";
    }

    public static class Deal
    {
        public const string DealsEndPoint = ApiEndpoint + "/deals";
        public const string DealEndPoint = DealsEndPoint + "/{id}";
        public const string DealContractsEndPoint = DealsEndPoint + "/{dealId}/contracts";
    }

    public static class Project
    {
        public const string ProjectsEndPoint = ApiEndpoint + "/projects";
        public const string ProjectEndPoint = ProjectsEndPoint + "/{id}";
    }

    public static class ProjectTask
    {
        public const string ProjectTasksEndPoint = Project.ProjectsEndPoint + "/{projectId}/tasks";
        public const string ProjectTaskEndPoint = ProjectTasksEndPoint + "/{id}";
    }

    public static class ProjectMember
    {
        public const string ProjectMembersEndPoint = Project.ProjectsEndPoint + "/{projectId}/members";
        public const string ProjectMemberEndPoint = ProjectMembersEndPoint + "/{id}";
    }

    public static class ProjectRisk
    {
        public const string ProjectRisksEndPoint = Project.ProjectsEndPoint + "/{projectId}/risks";
        public const string ProjectRiskEndPoint = ProjectRisksEndPoint + "/{id}";
    }

    public static class ProjectDocument
    {
        public const string ProjectDocumentsEndPoint = Project.ProjectsEndPoint + "/{projectId}/documents";
        public const string ProjectDocumentEndPoint = ProjectDocumentsEndPoint + "/{id}";
    }

    public static class ProjectHistory
    {
        public const string ProjectHistoriesEndPoint = Project.ProjectsEndPoint + "/{projectId}/histories";
        public const string ProjectHistoryEndPoint = ProjectHistoriesEndPoint + "/{id}";
    }

    public static class CompanyAsset
    {
        public const string CompanyAssetsEndPoint = ApiEndpoint + "/company-assets";
        public const string CompanyAssetEndPoint = CompanyAssetsEndPoint + "/{id}";
    }

    public static class DealActivity
    {
        public const string DealActivitiesEndPoint = Deal.DealsEndPoint + "/{dealId}/deal-activities";
        public const string DealActivityEndPoint = DealActivitiesEndPoint + "/{id}";
    }

    public static class Contract
    {
        public const string ContractsEndPoint = ApiEndpoint + "/contracts";
        public const string ContractEndPoint = ContractsEndPoint + "/{id}";
        public const string ContractProjectEndPoint = ContractsEndPoint + "/{contractId}/projects";
    }

    public static class BenefitDeduction
    {
        public const string BenefitDeductionsEndPoint = ApiEndpoint + "/benefit-deductions";
        public const string BenefitDeductionEndPoint = BenefitDeductionsEndPoint + "/{id}";
        public const string EmployeeAssignmentsEndPoint = BenefitDeductionsEndPoint + "/employee-assignments";
        public const string AssignEndPoint = BenefitDeductionsEndPoint + "/assign";
        public const string AssignmentEndPoint = BenefitDeductionsEndPoint + "/assign/{id}";
        public const string GetAllAssignEndPoint = BenefitDeductionsEndPoint + "/assign";
    }

    public static class Customer
    {
        public const string CustomersEndPoint = ApiEndpoint + "/customers";
        public const string CustomerEndPoint = CustomersEndPoint + "/{id}";
        public const string CustomerEmployeesEndPoint = CustomerEndPoint + "/employees";
        public const string CustomerEmployeesDealEndPoint = CustomerEmployeesEndPoint + "/deal";
        public const string CustomerEmployeesContractEndPoint = CustomerEmployeesEndPoint + "/contract";
        public const string CustomerUserEndPoint = CustomerEmployeesEndPoint + "/{userId}";
        public const string CustomerLeadsEndPoint = CustomerEndPoint + "/leads";
        public const string CustomerLeadEndPoint = CustomerLeadsEndPoint + "/{leadId}";
        public const string CustomerOrdersEndPoint = CustomerEndPoint + "/orders";
        public const string CustomerOverviewEndPoint = CustomersEndPoint + "/overview";
        public const string CustomerRatingsEndPoint = CustomerEndPoint + "/ratings";
        public const string CustomerCallsEndPoint = CustomerEndPoint + "/calls";
        public const string CustomerActivitiesEndPoint = CustomerEndPoint + "/activities";
        public const string CustomerDealsEndPoint = CustomerEndPoint + "/deals";
        public const string CustomerChatsEndPoint = CustomerEndPoint + "/chats";
        public const string CustomerChatEndPoint = CustomerChatsEndPoint + "/{conversationId}";
    }

    public static class EmployeeProcess
    {
        public const string EmployeeProcessesEndPoint = ApiEndpoint + "/employee-processes";
        public const string EmployeeProcessEndPoint = EmployeeProcessesEndPoint + "/{id}";
        public const string EmployeeProcessesOverviewEndPoint = EmployeeProcessesEndPoint + "/overview";
    }

    public static class Expense
    {
        public const string ExpensesEndpoint = Project.ProjectsEndPoint + "/{projectId}/expenses";
        public const string ExpenseEndpoint = ExpensesEndpoint + "/{id}";
        public const string ProjectExpensesEndPoint = Project.ProjectsEndPoint + "/{projectId}/total-expenses";
    }

    public static class OfficeSeat
    {
        public const string OfficeSeatsEndPoint = ApiEndpoint + "/office-seats";
        public const string OfficeSeatEndPoint = OfficeSeatsEndPoint + "/{id}";
    }

    public static class Attendance
    {
        public const string AttendancesEndPoint = ApiEndpoint + "/attendance";
        public const string AttendancesCheckOut = AttendancesEndPoint + "/checkout";
        public const string CurrentUserAttendancesEndPoint = AttendancesEndPoint + "/current-user";
        public const string AttendanceEndPoint = AttendancesEndPoint + "/{id}";
        public const string BulkAttendancesEndPoint = AttendancesEndPoint + "/bulk-dailly";
        public const string MonthlyAttendanceSummaryEndPoint = AttendancesEndPoint + "/monthly-summary";
        public const string UpdateAttendanceEndPoint = AttendancesEndPoint + "/{id}";
        public const string ImportAttendances = AttendancesEndPoint + "/import";
    }

    public static class LeaveRequest
    {
        public const string LeaveRequestsEndPoint = ApiEndpoint + "/leave-requests";
        public const string LeaveRequestEndPoint = LeaveRequestsEndPoint + "/{id}";
        public const string LeaveRequestsMyselfEndPoint = LeaveRequestsEndPoint + "/myself";
        public const string LeaveRequestsMyselfOverviewEndPoint = LeaveRequestsMyselfEndPoint + "/overview";
    }

    public static class Payroll
    {
        public const string ExportAnnualTax = PayrollsEndPoint + "/export/annual-tax";
        public const string ImportAllowancesEndPoint = PayrollsEndPoint + "/import-allowances";
        public const string PreviewPayrollsEndPoint = PayrollsEndPoint + "/preview";
        public const string AnnualTaxPayrollsEndPoint = PayrollsEndPoint + "/annual-tax";
        public const string AnnualTaxPayrollDetailEndPoint = AnnualTaxPayrollsEndPoint + "/{employeeId}";
        public const string PayrollsEndPoint = ApiEndpoint + "/payrolls";
        public const string PayrollEndPoint = PayrollsEndPoint + "/{id}";
        public const string GenerateMonthlyEndPoint = PayrollsEndPoint + "/generate-monthly";
        public const string ExportExcelEndPoint = PayrollsEndPoint + "/export/excel";
        public const string ExportPdfEndPoint = PayrollsEndPoint + "/export/pdf";
        public const string ExportDetailedEndPoint = PayrollsEndPoint + "/export/detailed";
        public const string ConfirmPaymentEndPoint = PayrollEndPoint + "/confirm-payment";
    }

    public static class TaxPolicy
    {
        public const string TaxPoliciesEndPoint = ApiEndpoint + "/tax-policies";
        public const string TaxPolicyEndPoint = TaxPoliciesEndPoint + "/{id}";
    }

    public static class TaxBracket
    {
        public const string TaxBracketsEndPoint = ApiEndpoint + "/tax-brackets";
        public const string TaxBracketEndPoint = TaxBracketsEndPoint + "/{id}";
    }

    public static class ProjectTaskActivity
    {
        public const string ProjectTaskActivitiesEndpoint = ApiEndpoint + "/project/{projectId}/tasks/{projectTaskId}";
    }

    public static class Department
    {
        public const string DepartmentsEndPoint = ApiEndpoint + "/departments";
        public const string DepartmentEndPoint = DepartmentsEndPoint + "/{id}";
    }

    public static class EmployeeProcessTask
    {
        public const string EmployeeProcessTasksEndPoint = EmployeeProcess.EmployeeProcessesEndPoint + "/{employeeProcessId}/tasks";
        public const string EmployeeProcessTaskEndPoint = EmployeeProcessTasksEndPoint + "/{id}";
        public const string EmployeeProcessTasksOverviewEndPoint = EmployeeProcessTasksEndPoint + "/overview";
    }

    public static class ProcessTask
    {
        public const string ProcessTasksEndPoint = ApiEndpoint + "/process-tasks";
        public const string ProcessTaskEndPoint = ProcessTasksEndPoint + "/{id}";
    }

    public static class OvertimeRequest
    {
        public const string OvertimeRequestsEndPoint = ApiEndpoint + "/overtimeRequests";
        public const string OvertimeRequestEndPoint = OvertimeRequestsEndPoint + "/{id}";
        public const string ApproveOvertimeRequestEndPoint = OvertimeRequestEndPoint + "/approve";
        public const string MyOvertimeRequestEndPoint = OvertimeRequestEndPoint + "/employee";
    }

    public static class Report
    {
        public const string ReportEndPoint = ApiEndpoint + "/report";
        public const string HrReportEndPoint = ReportEndPoint + "/hrm";
        public const string CrmReportEndPoint = ReportEndPoint + "/crm";
        public const string ProjectReportEndPoint = ReportEndPoint + "/project";

        public const string ProjectOverviewReportEndPoint = ProjectReportEndPoint + "/overview";
        public const string ProjectFinanceReportEndPoint = ProjectReportEndPoint + "/finance";
        public const string ProjectProgressReportEndPoint = ProjectReportEndPoint + "/progress";

        public const string HrSummaryReportEndPoint = HrReportEndPoint + "/overview";
        public const string HrDepartmentHeadCountReportEndPoint = HrReportEndPoint + "/department-head-count";
        public const string HrDepartmentPayrollReportEndPoint = HrReportEndPoint + "/department-payroll";
        public const string HrLeaveDistributionReportEndPoint = HrReportEndPoint + "/leave-distribution";
        public const string HrDailyWorkingHoursReportEndPoint = HrReportEndPoint + "/daily-working-hours";
    }

    public static class DealAttachment
    {
        public const string DealAttachmentsEndPoint = Deal.DealsEndPoint + "/{dealId}/attachments";
        public const string DealAttachmentEndPoint = DealAttachmentsEndPoint + "/{id}";
    }

    public static class JobTitle
    {
        public const string JobTitlesEndPoint = ApiEndpoint + "/job-titles";
        public const string JobTitleEndPoint = JobTitlesEndPoint + "/{id}";
    }

    public static class LeaveBalance
    {
        public const string LeaveBalancesEndPoint = ApiEndpoint + "/leave-balances";
        public const string LeaveBalanceEndPoint = LeaveBalancesEndPoint + "/{id}";
        public const string GenerateLeaveBalanceEndPoint = LeaveBalancesEndPoint + "/generate";
        public const string ResetAnnualLeaveLimitEndPoint = LeaveBalancesEndPoint + "/reset-annual-limit";
        public const string RemoveLeaveBalanceEndPoint = LeaveBalancesEndPoint + "/remove";
    }

    public static class Bank
    {
        public const string BanksEndPoint = ApiEndpoint + "/banks";
    }

    public static class Address
    {
        public const string ProvincesV1EndPoint = ApiEndpoint + "/provinces";
        public const string DistrictsV1EndPoint = ProvincesV1EndPoint + "/{provinceCode}/districts";
        public const string WardsV1EndPoint = DistrictsV1EndPoint + "/{districtCode}/wards";
        public const string ProvincesV2EndPoint = ApiEndpoint + "/new-provinces";
        public const string WardsV2EndPoint = ProvincesV2EndPoint + "/{provinceCode}/wards";
    }

    public static class WifiWhitelist
    {
        public const string WifiWhitelistsEndPoint = ApiEndpoint + "/wifi-whitelists";
        public const string WifiWhitelistEndPoint = WifiWhitelistsEndPoint + "/{id}";
    }

    public static class LeaveRequestApproval
    {
        public const string LeaveRequestApprovalEndpoint = ApiEndpoint + "/leave-request-approvals";
    }
    public static class Allowance
    {
        public const string AllowancesEndPoint = ApiEndpoint + "/allowance";
        public const string AllowanceEndPoint = AllowancesEndPoint + "/{id}";
    }

    public static class Tax
    {
        public const string TaxEndPoint = ApiEndpoint + "/tax";
        public const string TaxByTaxCodeEndPoint = TaxEndPoint + "/{taxCode}";
    }

    public static class Audit
    {
        public const string AuditsEndPoint = ApiEndpoint + "/audits";
    }

    public static class WorkRequest
    {
        public const string WorkRequestsEndPoint = ApiEndpoint + "/workrequests";
        public const string WorkRequestEndPoint = WorkRequestsEndPoint + "/{workRequestId}";
        public const string ApproveWorkRequestEndPoint = WorkRequestEndPoint + "/approve";
        public const string WorkRequestsForHrApproval = WorkRequestsEndPoint + "/hr-approvals";
        public const string WorkRequestsForMyApproval = WorkRequestsEndPoint + "/my-approvals";
        public const string WorkRequestDetailForMyApproval = WorkRequestsForMyApproval + "/{workRequestId}";
    }

    public static class Holiday
    {
        public const string HolidaysEndPoint = ApiEndpoint + "/holidays";
        public const string HolidayEndPoint = ApiEndpoint + "/{holidayId}";
        public const string SyncHolidayEndPoint = HolidaysEndPoint + "/sync-holiday";
        public const string NextHolidayEndPoint = HolidaysEndPoint + "/next-holiday";
    }

    public static class Collaborator
    {
        public const string CollaboratorsEndPoint = ApiEndpoint + "/collaborators";
        public const string CollaboratorEmployeeEndPoint = CollaboratorsEndPoint + "/employee";
        public const string CollaboratorEmployeePayrollEndPoint = CollaboratorsEndPoint + "/employee-payroll";
        public const string CollaboratorEmployeePayrollExportEndPoint = CollaboratorEmployeePayrollEndPoint + "/export";
        public const string CollaboratorEmployeePayrollDetailEndPoint = CollaboratorEmployeePayrollEndPoint + "/{payrollId}";
        public const string CollaboratorCustomersEndPoint = CollaboratorsEndPoint + "/customers";
        public const string CollaboratorCustomerDetailEndPoint = CollaboratorCustomersEndPoint + "/{customerId}";
        public const string CollaboratorDealsEndPoint = CollaboratorsEndPoint + "/deals";
        public const string CollaboratorDealDetailEndPoint = CollaboratorDealsEndPoint + "/{dealId}";
        public const string CollaboratorContactsEndPoint = CollaboratorCustomerDetailEndPoint + "/contacts";
        public const string CollaboratorContactDetailEndPoint = CollaboratorContactsEndPoint + "/{contactId}";
        public const string CollaboratorDealAttachmentsEndPoint = CollaboratorDealDetailEndPoint + "/attachments";
        public const string CollaboratorDealAttachmentDetailEndPoint = CollaboratorDealAttachmentsEndPoint + "/{id}";
    }

    public static class Contact
    {
        public const string ContactsEndPoint = Customer.CustomersEndPoint + "/{customerId}/contacts";
        public const string ContactDetailEndPoint = ContactsEndPoint + "/{id}";
        public const string ContactDetailDealsEndPoint = ContactsEndPoint + "/{id}/deals";
        public const string ContactDetailContractsEndPoint = ContactsEndPoint + "/{id}/contracts";
    }

    public static class Notification
    {
        public const string Notifications = ApiEndpoint + "/notifications";
        public const string ReadNotification = Notifications + "/{id}";
        public const string MarkAllAsRead = Notifications + "/read-all";
    }
    public static class Payment
    {
        public const string PaymentsEndpoint = Project.ProjectsEndPoint + "/{projectId}/Payment";
        public const string PaymentEndpoint = PaymentsEndpoint + "/{id}";
    }

    public static class RequestContract
    {
        public const string GetRequestContractsEndPoint = Customer.CustomersEndPoint + "/request-contracts";
        public const string GetDetailRequestContractsEndPoint = GetRequestContractsEndPoint + "/{id}";
        public const string RequestContractsEndPoint = Contract.ContractsEndPoint + "/{contractId}/request-contracts";
        public const string RequestContractEndPoint = RequestContractsEndPoint + "/{id}";
    }
    public static class Lead
    {
        public const string LeadsEndPoint = ApiEndpoint + "/leads";
        public const string LeadEndPoint = LeadsEndPoint + "/{id}";
        public const string ConvertLeadEndPoint = LeadEndPoint + "/convert";
        public const string LeadAssignEndPoint = LeadEndPoint + "/assign";
    }

    public static class Activity
    {
        public const string ActivitiesEndPoint = ApiEndpoint + "/activities";
        public const string ActivityEndPoint = ActivitiesEndPoint + "/{id}";
    }

    public static class Task
    {
        public const string TasksEndPoint = ApiEndpoint + "/tasks";
        public const string TaskEndPoint = TasksEndPoint + "/{id}";
    }
    public static class TaskFollower
    {
        public const string TaskFollowersEndPoint = Task.TasksEndPoint + "/{taskId}/followers";
    }
    public static class TaskReminder
    {
        public const string TaskRemindersEndPoint = Task.TasksEndPoint + "/{taskId}/reminders";
        public const string TaskReminderEndPoint = TaskRemindersEndPoint + "/{id}";
    }
}