using Application.Common.Localization;

namespace Application.Common.Constants;

public static class MessageConstants
{
    public static class MessageResponse
    {
        public static string Success => L.Get("MessageResponse_Success");
        public static string Fail => L.Get("MessageResponse_Fail");
    }

    public static class Common
    {
        public static string InvalidValue => L.Get("Common_InvalidValue");
        public static string OneFileIsAllowed => L.Get("Common_OneFileIsAllowed");
        public static string OnlyExtensionsAreAllowed => L.Get("Common_OnlyExtensionsAreAllowed");
        public static string MaximumAllowedEachBase64FileSizeIs => L.Get("Common_MaximumAllowedEachBase64FileSizeIs");
    }

    public static class Auth
    {
        public static string CannotFindUser => L.Get("Auth_CannotFindUser");
        public static string UserDisabled => L.Get("Auth_UserDisabled");
        public static string EmployeeResigned => L.Get("Auth_EmployeeResigned");
        public static string AzureAdNotConfigured => L.Get("Auth_AzureAdNotConfigured");
        public static string TokenIsValid => L.Get("Auth_TokenIsValid");
        public static string InvalidRefreshToken => L.Get("Auth_InvalidRefreshToken");
        public static string InvalidToken => L.Get("Auth_InvalidToken");
    }

    public static class Credentials
    {
        public static string UsernameRequired => L.Get("Credentials_UsernameRequired");
        public static string EmailInvalid => L.Get("Credentials_EmailInvalid");
        public static string PasswordRequired => L.Get("Credentials_PasswordRequired");
        public static string PasswordTooShort => L.Get("Credentials_PasswordTooShort");
        public static string PasswordTooLong => L.Get("Credentials_PasswordTooLong");
        public static string PasswordRequireUpper => L.Get("Credentials_PasswordRequireUpper");
        public static string PasswordRequireLower => L.Get("Credentials_PasswordRequireLower");
        public static string PasswordRequireDigit => L.Get("Credentials_PasswordRequireDigit");
        public static string PasswordRequireSpecial => L.Get("Credentials_PasswordRequireSpecial");
        public static string PasswordNoWhitespace => L.Get("Credentials_PasswordNoWhitespace");
    }

    public static class User
    {
        public static string NotFound => L.Get("User_NotFound");
        public static string ConfirmPassword => L.Get("User_ConfirmPassword");
        public static string UserNameExists => L.Get("User_UserNameExists");
        public static string EmailExists => L.Get("User_EmailExists");
        public static string PhoneExists => L.Get("User_PhoneExists");
        public static string OnlyOneRole => L.Get("User_OnlyOneRole");
        public static string Success => L.Get("User_Success");
        public static string Fail => L.Get("User_Fail");
        public static string CannotDeleteSelf => L.Get("User_CannotDeleteSelf");
        public static string AlreadyDeleted => L.Get("User_AlreadyDeleted");
        public static string AuthenticationFailed => L.Get("User_AuthenticationFailed");
        public static string DeleteSuccess => L.Get("User_DeleteSuccess");
        public static string EmailRequired => L.Get("User_EmailRequired");
        public static string EmailInvalid => L.Get("User_EmailInvalid");
        public static string UsernameRequired => L.Get("User_UsernameRequired");
        public static string UsernameInvalid => L.Get("User_UsernameInvalid");
        public static string FirstNameRequired => L.Get("User_FirstNameRequired");
        public static string LastNameRequired => L.Get("User_LastNameRequired");
        public static string PasswordRequired => L.Get("User_PasswordRequired");
        public static string PasswordLength => L.Get("User_PasswordLength");
        public static string PasswordNoWhitespace => L.Get("User_PasswordNoWhitespace");
        public static string PasswordRequireUpper => L.Get("User_PasswordRequireUpper");
        public static string PasswordRequireLower => L.Get("User_PasswordRequireLower");
        public static string PasswordRequireDigit => L.Get("User_PasswordRequireDigit");
        public static string PasswordRequireSpecial => L.Get("User_PasswordRequireSpecial");
        public static string ConfirmPasswordRequired => L.Get("User_ConfirmPasswordRequired");
        public static string ConfirmPasswordNotMatch => L.Get("User_ConfirmPasswordNotMatch");
        public static string RoleRequired => L.Get("User_RoleRequired");
        public static string ManagerRequired => L.Get("User_ManagerRequired");
        public static string StatusRequired => L.Get("User_StatusRequired");
        public static string InvalidPhoneNumber => L.Get("User_InvalidPhoneNumber");
        public static string InvalidEmailorPasswork => L.Get("User_InvalidEmailorPasswork");
        public static string OtpResendCooldown => L.Get("User_OtpResendCooldown");
        public static string ResetTokenInvalid => L.Get("User_ResetTokenInvalid");
        public static string OtpInvalid => L.Get("User_OtpInvalid");
        public static string OtpExpired => L.Get("User_OtpExpired");
        public static string UserNotFound => L.Get("User_UserNotFound");
        public static string CurrentPassIncorrect => L.Get("User_CurrentPassIncorrect");
        public static string ChangePasswordSuccessFully => L.Get("User_ChangePasswordSuccessFully");
        public static string VerifyPassword => L.Get("User_VerifyPassword");
        public static string InvalidEmailorPassword => L.Get("User_InvalidEmailorPassword");
        public static string CannotUpdateProfile => L.Get("User_CannotUpdateProfile");
        public static string ManagerNotFound => L.Get("User_ManagerNotFound");
        public static string CannotBeOwnManager => L.Get("User_CannotBeOwnManager");
        public static string BirthdayInvalid => L.Get("User_BirthdayInvalid");
        public static string GenderInvalid => L.Get("User_GenderInvalid");
        public static string FullNameRequired => L.Get("User_FullNameRequired");
        public static string FullNameLength => L.Get("User_FullNameLength");
        public static string LoginRateLimitExceeded => L.Get("User_LoginRateLimitExceeded");
    }

    public static class Role
    {
        public static string NotFound => L.Get("Role_NotFound");
        public static string AlreadyExists => L.Get("Role_AlreadyExists");
        public static string CannotDeactivateWhenHasUsers => L.Get("Role_CannotDeactivateWhenHasUsers");
        public static string CannotDeleteWhenHasUsers => L.Get("Role_CannotDeleteWhenHasUsers");
        public static string CannotUpdateSuperAdministrator => L.Get("Role_CannotUpdateSuperAdministrator");
    }

    public static class Deal
    {
        public static string DealNameRequired => L.Get("Deal_DealNameRequired");
        public static string DealNameLength => L.Get("Deal_DealNameLength");
        public static string DealNameInvalidCharacters => L.Get("Deal_DealNameInvalidCharacters");
        public static string DealNotFound => L.Get("Deal_DealNotFound");
        public static string DealCreatedSuccessfully => L.Get("Deal_DealCreatedSuccessfully");
        public static string DealUpdatedSuccessfully => L.Get("Deal_DealUpdatedSuccessfully");
        public static string DealDeletedSuccessfully => L.Get("Deal_DealDeletedSuccessfully");
        public static string DealCreatedFailed => L.Get("Deal_DealCreatedFailed");
        public static string DealUpdatedFailed => L.Get("Deal_DealUpdatedFailed");
        public static string DealDeletedFailed => L.Get("Deal_DealDeletedFailed");
        public static string CannotTransitionFromWon => L.Get("Deal_CannotTransitionFromWon");
        public static string RequireAttachmentForWon => L.Get("Deal_RequireAttachmentForWon");
        public static string RequireDealForWon => L.Get("Deal_RequireDealForWon");
        public static string CannotAddActivityToArchived => L.Get("Deal_CannotAddActivityToArchived");
        public static string CannotAddAttachmentToArchived => L.Get("Deal_CannotAddAttachmentToArchived");
        public static string ExpectedCloseDateMustBeLessThan5YearsLater => L.Get("Deal_ExpectedCloseDateMustBeLessThan5YearsLater");
        public static string DealEditNotAllowedWhenSuccess => L.Get("Deal_DealEditNotAllowedWhenSuccess");
        public static string DealArchiveReasonRequired => L.Get("Deal_DealArchiveReasonRequired");
        public static string DealDateRule => L.Get("Deal_DealDateRule");
        public static string AssignValidCustomer => L.Get("Deal_AssignValidCustomer");
        public static string NotAllowed => L.Get("Deal_NotAllowed");
        public static string CannotChangeStatusWithoutAmountandExpectedDate =>
            L.Get("Deal_CannotChangeStatusWithoutAmountandExpectedDate");
    }

    public static class Activity
    {
        public static string NotFound => L.Get("Activity_NotFound");
        public static string CreatedSuccessfully => L.Get("Activity_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("Activity_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("Activity_DeletedSuccessfully");
        public static string CreatedFailed => L.Get("Activity_CreatedFailed");
        public static string UpdatedFailed => L.Get("Activity_UpdatedFailed");
        public static string DeletedFailed => L.Get("Activity_DeletedFailed");
        public static string RelatedEntityNotFound => L.Get("Activity_RelatedEntityNotFound");
    }

    public static class Device
    {
        public static string NotFound => L.GetVi("Device_NotFound");
        public static string CodeAlreadyExists => L.GetVi("Device_CodeAlreadyExists");
        public static string CreatedSuccessfully => L.GetVi("Device_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.GetVi("Device_UpdatedSuccessfully");
        public static string CreatedFailed => L.GetVi("Device_CreatedFailed");
        public static string UpdatedFailed => L.GetVi("Device_UpdatedFailed");
        public static string RetrievedSuccessfully => L.GetVi("Device_RetrievedSuccessfully");
        public static string ListRetrievedSuccessfully => L.GetVi("Device_ListRetrievedSuccessfully");
        public static string NotCamera => L.Get("Device_NotCamera");
        public static string CameraOffline => L.Get("Device_CameraOffline");
    }

    public static class DealActivity
	{
        public static string DealActivityNotFound => L.Get("DealActivity_DealActivityNotFound");
        public static string DealActivitiesNotFound => L.Get("DealActivity_DealActivitiesNotFound");
        public static string DealActivityCreatedSuccessfully => L.Get("DealActivity_DealActivityCreatedSuccessfully");
        public static string DealActivityUpdatedSuccessfully => L.Get("DealActivity_DealActivityUpdatedSuccessfully");
        public static string DealActivityDeletedSuccessfully => L.Get("DealActivity_DealActivityDeletedSuccessfully");
        public static string DealActivityCreatedFailed => L.Get("DealActivity_DealActivityCreatedFailed");
        public static string DealActivityUpdatedFailed => L.Get("DealActivity_DealActivityUpdatedFailed");
        public static string DealActivityDeletedFailed => L.Get("DealActivity_DealActivityDeletedFailed");
        public static string RangeScheduleDate => L.Get("DealActivity_RangeScheduleDate");
        public static string CannotCreateActivityWhenDealClosed => L.Get("DealActivity_CannotCreateActivityWhenDealClosed");
    }

    public static class DealAttachment
    {
        public static string NotFound => L.Get("DealAttachment_NotFound");
        public static string AlreadyExists => L.Get("DealAttachment_AlreadyExists");
        public static string CreatedSuccessfully => L.Get("DealAttachment_CreatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("DealAttachment_DeletedSuccessfully");
        public static string CreatedFailed => L.Get("DealAttachment_CreatedFailed");
        public static string DeletedFailed => L.Get("DealAttachment_DeletedFailed");
    }

    public static class Employee
    {
        public static string EmployeeNotFound => L.Get("Employee_EmployeeNotFound");
        public static string BankNotFound => L.Get("Employee_BankNotFound");
        public static string BankAccountNumberInvalid => L.Get("Employee_BankAccountNumberInvalid");
        public static string BankCurrencyInvalid => L.Get("Employee_BankCurrencyInvalid");
        public static string CompensationProfileRequired => L.Get("Employee_CompensationProfileRequired");
        public static string PayrollNotFound => L.Get("Employee_PayrollNotFound");
        public static string PayrollAlreadyPaid => L.Get("Employee_PayrollAlreadyPaid");
        public static string PayrollGeneratedSuccessfully => L.Get("Employee_PayrollGeneratedSuccessfully");
        public static string PayrollUpdatedSuccessfully => L.Get("Employee_PayrollUpdatedSuccessfully");
        public static string PayrollConfirmedSuccessfully => L.Get("Employee_PayrollConfirmedSuccessfully");
    }

    public static class Customer
    {
        public static string CustomerNotFound => L.Get("Customer_CustomerNotFound");
        public static string CustomerCreatedSuccessfully => L.Get("Customer_CustomerCreatedSuccessfully");
        public static string AssignEmployeeSuccessfully => L.Get("Customer_AssignEmployeeSuccessfully");
        public static string CustomerUpdatedSuccessfully => L.Get("Customer_CustomerUpdatedSuccessfully");
        public static string CustomerDeletedSuccessfully => L.Get("Customer_CustomerDeletedSuccessfully");
        public static string RemoveEmployeeSuccessfully => L.Get("Customer_RemoveEmployeeSuccessfully");
        public static string CustomerCreatedFailed => L.Get("Customer_CustomerCreatedFailed");
        public static string AssignEmployeeFailed => L.Get("Customer_AssignEmployeeFailed");
        public static string CustomerUpdatedFailed => L.Get("Customer_CustomerUpdatedFailed");
        public static string CustomerDeletedFailed => L.Get("Customer_CustomerDeletedFailed");
        public static string RemoveEmployeeFailed => L.Get("Customer_RemoveEmployeeFailed");
        public static string CompanyNameOrTaxCodeAlreadyExists => L.Get("Customer_CompanyNameOrTaxCodeAlreadyExists");
        public static string CannotDeleteWithActiveDeals => L.Get("Customer_CannotDeleteWithActiveDeals");
        public static string CannotDeleteWithActiveContracts => L.Get("Customer_CannotDeleteWithActiveContracts");
        public static string CannotDeleteWithActiveProjects => L.Get("Customer_CannotDeleteWithActiveProjects");
        public static string CustomerDateRule => L.Get("Customer_CustomerDateRule");
        public static string CustomerNameRule => L.Get("Customer_CustomerNameRule");
        public static string NotAllowed => L.Get("Customer_NotAllowed");
        public static string EmployeeAssigned => L.Get("Customer_EmployeeAssigned");
        public static string EmployeeNotAssigned => L.Get("Customer_EmployeeNotAssigned");
        public static string EmployeeDealExist => L.Get("Customer_EmployeeDealExist");
        public static string BothDatesRequired => L.Get("Customer_BothDatesRequired");
        public static string ToDateAfterFromDate => L.Get("Customer_ToDateAfterFromDate");
        public static string CustomerNameRequired => L.Get("Customer_NameRequired");
        public static string CustomerNameLength => L.Get("Customer_NameLength");
        public static string TaxCodeRequired => L.Get("Customer_TaxCodeRequired");
        public static string TaxCodeLength => L.Get("Customer_TaxCodeLength");
        public static string TaxCodeInvalid => L.Get("Customer_TaxCodeInvalid");
        public static string AddressLength => L.Get("Customer_AddressLength");
        public static string AddressInvalid => L.Get("Customer_AddressInvalid");
        public static string ZipCodeRequired => L.Get("Customer_ZipCodeRequired");
        public static string ZipCodeInvalid => L.Get("Customer_ZipCodeInvalid");
        public static string WebsiteNoWhitespace => L.Get("Customer_WebsiteNoWhitespace");
        public static string WebsiteInvalid => L.Get("Customer_WebsiteInvalid");
        public static string WebsiteLength => L.Get("Customer_WebsiteLength");
    }

    public static class FileAttachment
    {
        public static string FileAttachmentAlreadyExists => L.Get("FileAttachment_FileAttachmentAlreadyExists");
        public static string FileAttachmentNotFound => L.Get("FileAttachment_FileAttachmentNotFound");
        public static string FileAttachmentCreatedSuccessfully => L.Get("FileAttachment_FileAttachmentCreatedSuccessfully");
        public static string FileAttachmentUpdatedSuccessfully => L.Get("FileAttachment_FileAttachmentUpdatedSuccessfully");
        public static string FileAttachmentDeletedSuccessfully => L.Get("FileAttachment_FileAttachmentDeletedSuccessfully");
        public static string FileAttachmentCreatedFailed => L.Get("FileAttachment_FileAttachmentCreatedFailed");
        public static string FileAttachmentUpdatedFailed => L.Get("FileAttachment_FileAttachmentUpdatedFailed");
        public static string FileAttachmentDeletedFailed => L.Get("FileAttachment_FileAttachmentDeletedFailed");
    }

    public static class FileAttachmentMessages
    {
        public static string InvalidId => L.Get("FileAttachmentMessages_InvalidId");
    }

    public static class UserGroup
    {
        public static string NotFound => L.Get("UserGroup_NotFound");
        public static string AlreadyExists => L.Get("UserGroup_AlreadyExists");
        public static string CreatedSuccessfully => L.Get("UserGroup_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("UserGroup_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("UserGroup_DeletedSuccessfully");
        public static string CreatedFailed => L.Get("UserGroup_CreatedFailed");
        public static string UpdatedFailed => L.Get("UserGroup_UpdatedFailed");
        public static string DeletedFailed => L.Get("UserGroup_DeletedFailed");
    }

    public static class Bank
    {
        public static string ErrorGetBank => L.Get("Bank_ErrorGetBank");
    }

    public static class Address
    {
        public static string ErrorGetProvince => L.Get("Address_ErrorGetProvince");
        public static string ErrorGetDistricts => L.Get("Address_ErrorGetDistricts");
        public static string ErrorGetWards => L.Get("Address_ErrorGetWards");
    }

    public static class Tax
    {
        public static string TaxNotFound => L.Get("Tax_TaxNotFound");
    }

    public static class Contact
    {
        public static string EmailAlreadyExist = L.Get("Contact_EmailAlreadyExist");
        public static string PhoneAlreadyExist = L.Get("Contact_PhoneAlreadyExist");
        public static string CustomerNotFound => L.Get("Contact_CustomerNotFound");
        public static string ContactNotFound => L.Get("Contact_ContactNotFound");
        public static string ContactAlreadyExist => L.Get("Contact_ContactAlreadyExist");
        public static string CreateContactSuccessfully => L.Get("Contact_CreateContactSuccessfully");
        public static string UpdateContactSuccessfully => L.Get("Contact_UpdateContactSuccessfully");
        public static string DeleteContactSuccessfully => L.Get("Contact_DeleteContactSuccessfully");
        public static string CreateContactFailed => L.Get("Contact_CreateContactFailed");
        public static string UpdateContactFailed => L.Get("Contact_UpdateContactFailed");
        public static string DeleteContactFailed => L.Get("Contact_DeleteContactFailed");
        public static string InvalidPhoneNumber => L.Get("Contact_InvalidPhoneNumber");
        public static string FullNameLength => L.Get("Contact_FullNameLength");
        public static string PositionLength => L.Get("Contact_PositionLength");
        public static string InvalidEmail => L.Get("Contact_InvalidEmail");
        public static string ContactExistDeal => L.Get("Contact_ContactExistDeal");
        public static string BothDatesRequired => L.Get("Contact_BothDatesRequired");
        public static string ToDateAfterFromDate => L.Get("Contact_ToDateAfterFromDate");
    }
    public static class Notification
    {
        public static string Success => L.Get("Notification_Success");
        public static string Fail => L.Get("Notification_Fail");
        public static string NotFound => L.Get("Notification_NotFound");
        public static string NotYou => L.Get("Notification_NotYou");
        public static string UserNotFound => L.Get("Notification_UserNotFound");
        public static string DeleteSuccess => L.Get("Notification_DeleteSuccess");
        public static string DeleteFail => L.Get("Notification_DeleteFail");
        public static string DeleteAllSuccess => L.Get("Notification_DeleteAllSuccess");
        public static string MarkAllReadSuccess => L.Get("Notification_MarkAllReadSuccess");
        public static string AlreadyReadAll => L.Get("Notification_AlreadyReadAll");
        public static string NothingToDelete => L.Get("Notification_NothingToDelete");
    }

    public static class CallCenter
    {
        public static string GetTokenFailed => L.Get("CallCenter_GetTokenFailed");
        public static string WidgetAuthenticatedSuccessfully => L.Get("CallCenter_WidgetAuthenticatedSuccessfully");
    }

    public class Rating
    {
        public static string NotFoundRating => L.Get("Rating_NotFoundRating");
    }

    public class Lead
    {
        public static string Exsited => L.Get("Lead_Exsited");
        public static string NotFound => L.Get("Lead_LeadNotFound");
        public static string LeadNotFound => L.Get("Lead_LeadNotFound");
        public static string ValidName => L.Get("Lead_ValidName");
        public static string Success => L.Get("Lead_Success");
        public static string Delete => L.Get("Lead_Delete");
        public static string PhoneDuplicate => L.Get("Lead_PhoneDuplicate");
        public static string EmailDuplicate => L.Get("Lead_EmailDuplicate");
        public static string ConvertedCannotEdit => L.Get("Lead_ConvertedCannotEdit");
        public static string ConvertedCannotDelete => L.Get("Lead_ConvertedCannotDelete");
        public static string QualifiedToConvert => L.Get("Lead_QualifiedToConvert");
        public static string ConvertSuccess => L.Get("Lead_ConvertSuccess");
        public static string ConvertFailed => L.Get("Lead_ConvertFailed");
        public static string NameRequired => L.Get("Lead_NameRequired");
        public static string NameLength => L.Get("Lead_NameLength");
        public static string NameWhitespace => L.Get("Lead_NameWhitespace");
        public static string PhoneRequiredIfNoEmail => L.Get("Lead_PhoneRequiredIfNoEmail");
        public static string PhoneFormat => L.Get("Lead_PhoneFormat");
        public static string EmailFormat => L.Get("Lead_EmailFormat");
        public static string SourceRequired => L.Get("Lead_SourceRequired");
        public static string SourceInvalid => L.Get("Lead_SourceInvalid");
        public static string DescriptionLength => L.Get("Lead_DescriptionLength");
        public static string DisqualifiedReasonRequired => L.Get("Lead_DisqualifiedReasonRequired");
        public static string DisqualifiedReasonLength => L.Get("Lead_DisqualifiedReasonLength");
        public static string StatusInvalid => L.Get("Lead_StatusInvalid");
        public static string NoSalesActive => L.Get("Lead_NoSalesActive");
        public static string StatusTransitionInvalid => L.Get("Lead_StatusTransitionInvalid");
        public static string DuplicateFound => L.Get("Lead_DuplicateFound");
        public static string AssignedSuccessfully => L.Get("Lead_AssignedSuccessfully");
        public static string AssignedFailed => L.Get("Lead_AssignedFailed");
        public static string AssigneeNotTelesale => L.Get("Lead_AssigneeNotTelesale");
        public static string CannotAssignConverted => L.Get("Lead_CannotAssignConverted");
    }
    public class Task
    {
        public static string NotFound => L.Get("Task_NotFound");
        public static string DeleteNotPermission => L.Get("Task_DeleteNotPermission");
        public static string DeleteSuccess => L.Get("Task_DeleteSuccess");
        public static string DeleteFailed => L.Get("Task_DeleteFailed");
        public static string UpdateSuccess => L.Get("Task_UpdateSuccess");
        public static string UpdateFailed => L.Get("Task_UpdateFailed");
        public static string NameRequired => L.Get("Task_NameRequired");
        public static string NameMaxLength => L.Get("Task_NameMaxLength");
        public static string DateDueInvalid => L.Get("Task_DateDueInvalid");
        public static string CreateSuccess => L.Get("Task_CreateSuccess");
        public static string CreateFailed => L.Get("Task_CreateFailed");
        public static string AssignedUserNotFound => L.Get("Task_AssignedUserNotFound");
        public static string CannotChangeCompletedStatus => L.Get("Task_CannotChangeCompletedStatus");
        public static string InvalidStatusTransition => L.Get("Task_InvalidStatusTransition");
        public static string ReopenRequireUpdateDueDate => L.Get("Task_ReopenRequireUpdateDueDate");
        public static string DateStartNotPast => L.Get("Task_DateStartNotPast");
        public static string DateDueNotPast => L.Get("Task_DateDueNotPast");
        public static string CancelReasonRequired => L.Get("Task_CancelReasonRequired");
        public static string StatusInvalid => L.Get("Task_StatusInvalid");
        public static string RelatedInvalid => L.Get("Task_RelatedInvalid");
    }
    public static class TaskStatus
    {
        public static string NotStarted => L.Get("TaskStatus_NotStarted");
        public static string Started => L.Get("TaskStatus_Started");
        public static string Completed => L.Get("TaskStatus_Completed");
        public static string Cancelled => L.Get("TaskStatus_Cancelled");
        public static string Deferred => L.Get("TaskStatus_Deferred");
    }
    public static class TaskReminder
    {
        public static string NotFound => L.Get("TaskReminder_NotFound");
        public static string ReminderTimeNotPast => L.Get("TaskReminder_ReminderTimeNotPast");
        public static string MethodNotAllow => L.Get("TaskReminder_MethodNotAllow");
        public static string DeleteSucces => L.Get("TaskReminder_DeleteSucces");
        public static string CannotUpdate => L.Get("TaskReminder_CannotUpdate");
        public static string UpdateSucces => L.Get("TaskReminder_UpdateSucces");
    }
    public static class TaskFollower
    {
        public static string Followed => L.Get("TaskFollower_Followed");
        public static string FolloweSucces => L.Get("TaskFollower_FolloweSucces");
        public static string NotFollowed => L.Get("TaskFollower_NotFollowed");
        public static string UnFolloweSucces => L.Get("TaskFollower_UnFolloweSucces");
    }

    public static class Project
    {
        public static string NotFound => L.GetVi("Project_NotFound");
        public static string AlreadyExists => L.GetVi("Project_AlreadyExists");
        public static string IndustryNotFound => L.GetVi("Project_IndustryNotFound");
        public static string PartnerNotFound => L.GetVi("Project_PartnerNotFound");
    }

    public static class Industry
    {
        public static string NotFound => L.Get("Industry_NotFound");
        public static string AlreadyExists => L.Get("Industry_AlreadyExists");
        public static string CreatedSuccessfully => L.Get("Industry_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("Industry_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("Industry_DeletedSuccessfully");
    }

    public static class Partner
    {
        public static string NotFound => L.GetVi("Partner_NotFound");
        public static string AlreadyExists => L.GetVi("Partner_AlreadyExists");
        public static string CreatedSuccessfully => L.GetVi("Partner_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.GetVi("Partner_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.GetVi("Partner_DeletedSuccessfully");
    }

    public static class Product
    {
        public static string IndustryNotFound => L.GetVi("Product_IndustryNotFound");
        public static string NotFound => L.GetVi("Product_NotFound");
        public static string OutOfStock => L.GetVi("Product_OutOfStock");
        public static string Discontinued => L.GetVi("Product_Discontinued");
        public static string Unavailable => L.GetVi("Product_Unavailable");
        public static string AlreadyExists => L.GetVi("Product_AlreadyExists");
        public static string CreatedSuccessfully => L.GetVi("Product_CreatedSuccessfully");
        public static string CreatedFailed => L.GetVi("Product_CreatedFailed");
        public static string SlugAlreadyExists => L.GetVi("Product_SlugAlreadyExists");
        public static string UpdatedSuccessfully => L.GetVi("Product_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.GetVi("Product_DeletedSuccessfully");
        public static string CannotUpdateWhenHasOrderItems => L.GetVi("Product_CannotUpdateWhenHasOrderItems");
        public static string CannotDeleteWhenHasOrderItems => L.GetVi("Product_CannotDeleteWhenHasOrderItems");
        public static string AddOnCustomizationRequiresCustomizableBase => L.GetVi("Product_AddOnCustomizationRequiresCustomizableBase");
        public static string HaveNoChaBoOptionWithCustomizableBase => L.GetVi("Product_HaveNoChaBoOptionWithCustomizableBase");
        public static string CategoryNotFound => L.GetVi("Product_CategoryNotFound");
        public static string InvalidCustomizationConfiguration => L.GetVi("Product_InvalidCustomizationConfiguration");
        public static string CannotActivateWhenCategoryInactive => L.GetVi("Product_CannotActivateWhenCategoryInactive");
    }
	public static class Store
	{
		public static string NotFound => L.GetVi("Store_NotFound");
		public static string AlreadyExists => L.GetVi("Store_AlreadyExists");
		public static string NameAlreadyExists => L.GetVi("Store_NameAlreadyExists");
		public static string AddressAlreadyExists => L.GetVi("Store_AddressAlreadyExists");

		public static string CreatedSuccessfully => L.GetVi("Store_CreatedSuccessfully");
		public static string CreatedFailed => L.GetVi("Store_CreatedFailed");

		public static string UpdatedSuccessfully => L.GetVi("Store_UpdatedSuccessfully");
		public static string UpdatedFailed => L.GetVi("Store_UpdatedFailed");

		public static string DeletedSuccessfully => L.GetVi("Store_DeletedSuccessfully");
		public static string DeletedFailed => L.GetVi("Store_DeletedFailed");

		public static string InvalidOpenCloseTime => L.GetVi("Store_InvalidOpenCloseTime");

		public static string ProvinceNotFound => L.GetVi("Store_ProvinceNotFound");
		public static string WardNotFound => L.GetVi("Store_WardNotFound");

		public static string NameRequired => L.GetVi("Store_NameRequired");
		public static string NameMaxLength => L.GetVi("Store_NameMaxLength");

		public static string CodeRequired => L.GetVi("Store_CodeRequired");
		public static string CodeMaxLength => L.GetVi("Store_CodeMaxLength");
		public static string CodeAlreadyExists => L.GetVi("Store_CodeAlreadyExists");

		public static string AddressRequired => L.GetVi("Store_AddressRequired");
		public static string AddressMaxLength => L.GetVi("Store_AddressMaxLength");

		public static string PhoneNumberRequired => L.GetVi("Store_PhoneNumberRequired");
		public static string InvalidPhoneNumber => L.GetVi("Store_InvalidPhoneNumber");

		public static string LatitudeInvalid => L.GetVi("Store_LatitudeInvalid");
		public static string LongitudeInvalid => L.GetVi("Store_LongitudeInvalid");

		public static string StoreNotFound => L.GetVi("Store_NotFound");
		public static string StoreAlreadyDeleted => L.GetVi("Store_AlreadyDeleted");
		public static string StoreDeletedSuccessfully => L.GetVi("Store_DeletedSuccessfully");

        public static string AlreadyDeleted => L.GetVi("Store_AlreadyDeleted");
        public static string OpenTimeRequired => L.GetVi("Store_OpenTimeRequired");
        public static string CloseTimeRequired => L.GetVi("Store_CloseTimeRequired");

    }

    public static class Order
    {
        public static string NotFound => L.GetVi("Order_NotFound");
        public static string CodeRequired => L.GetVi("Order_CodeRequired");
        public static string CreatedSuccessfully => L.GetVi("Order_CreatedSuccessfully");
        public static string StatusUpdatedSuccessfully => L.GetVi("Order_StatusUpdatedSuccessfully");
        public static string CustomerNameRequired => L.GetVi("Order_CustomerNameRequired");
        public static string CustomerPhoneRequired => L.GetVi("Order_CustomerPhoneRequired");
        public static string InvalidProvince => L.GetVi("Order_InvalidProvince");
        public static string InvalidWard => L.GetVi("Order_InvalidWard");
        public static string InvalidCheckoutData => L.GetVi("Order_InvalidCheckoutData");
        public static string DeliveryAddressRequired => L.GetVi("Order_DeliveryAddressRequired");
        public static string DeliveryTypeInvalid => L.GetVi("Order_DeliveryTypeInvalid");
        public static string InvalidScheduledAt => L.GetVi("Order_InvalidScheduledAt");
        public static string InvalidItems => L.GetVi("Order_InvalidItems");
        public static string MaxItemsPerOrder => L.GetVi("Order_MaxItemsPerOrder");
        public static string DeliveryFeeInvalid => L.GetVi("Order_DeliveryFeeInvalid");
        public static string DiscountAmountInvalid => L.GetVi("Order_DiscountAmountInvalid");
        public static string ProductIdInvalid => L.GetVi("Order_ProductIdInvalid");
        public static string QuantityInvalid => L.GetVi("Order_QuantityInvalid");
        public static string CustomizationOptionIdInvalid => L.GetVi("Order_CustomizationOptionIdInvalid");
        public static string PhoneAndOrderCodeRequired => L.GetVi("Order_PhoneAndOrderCodeRequired");
        public static string TrackingTokenRequired => L.GetVi("Order_TrackingTokenRequired");
        public static string PaymentTokenRequired => L.GetVi("Order_PaymentTokenRequired");
        public static string LookupFound => L.GetVi("Order_LookupFound");
        public static string TrackingLoaded => L.GetVi("Order_TrackingLoaded");
        public static string ResultLoaded => L.GetVi("Order_ResultLoaded");
        public static string CustomerNameAndPhoneRequired => L.GetVi("Order_CustomerNameAndPhoneRequired");
        public static string ScheduledTimeRequired => L.GetVi("Order_ScheduledTimeRequired");

        public static string EmailNotNull = L.GetVi("Order_EmailIsRequired");
        public static string EmailMustBeFrom5To100Characters = L.GetVi("Order_EmailMustBeFrom5To100Characters");
        public static string EmailNotValid = L.GetVi("Order_EmailNotValid");
        public static string ScheduledSlotInvalidFormat = L.GetVi("Order_ScheduledSlotInvalidFormat");
        public static string CustomerNameTooLong = L.GetVi("Order_CustomerNameTooLong");
        public static string CustomerPhoneInvalid = L.GetVi("Order_CustomerPhoneInvalid");
        public static string CustomerNameTooShort = L.GetVi("Order_CustomerNameTooShort");
        public static string InvalidStatusTransition = L.GetVi("Order_InvalidStatusTransition");
        public static string AlreadyCompletedOrCancelled = L.GetVi("Order_AlreadyCompletedOrCancelled");
        public static string OnlyPaidOrdersCanAdvance = L.GetVi("Order_OnlyPaidOrdersCanAdvance");
        public static string NoFurtherAdvanceStep = L.GetVi("Order_NoFurtherAdvanceStep");
        public static string RevealTimeNotReached = L.GetVi("Order_RevealTimeNotReached");
        public static string StoreRequired => L.Get("Order_StoreRequired");
        public static string StoreCurrentlyClosed => L.GetVi("Order_StoreCurrentlyClosed");
        public static string StoreWillCloseWithin30Minutes => L.Get("Order_StoreWillCloseWithin30Minutes");
        public static string SelectedDeliverySlotOutsideOperatingHours => L.Get("Order_SelectedDeliverySlotOutsideOperatingHours");
        public static string SelectedDeliverySlotWithin30MinutesBeforeStoreClosing => L.Get("Order_SelectedDeliverySlotWithin30MinutesBeforeStoreClosing");
        public static string CounterOrderCreatedSuccessfully => L.Get("Order_CounterOrderCreatedSuccessfully");
        public static string OrderBoardSnapshotLoadedSuccessfully => L.Get("Order_OrderBoardSnapshotLoadedSuccessfully");
        public static string OrderCodeRequired => L.Get("Order_OrderCodeRequired");
        public static string CloudOrderNotFound => L.Get("Order_CloudOrderNotFound");
        public static string CloudOrderDetailLoadedSuccessfully => L.Get("Order_CloudOrderDetailLoadedSuccessfully");
        public static string CloudOrderMarkedAsPrinted => L.Get("Order_CloudOrderMarkedAsPrinted");
        public static string NoPendingCloudOrderFound => L.Get("Order_NoPendingCloudOrderFound");
        public static string LatestCloudOrderLoaded => L.Get("Order_LatestCloudOrderLoaded");
        public static string ReceiptPrintDataGeneratedSuccessfully => L.Get("Order_ReceiptPrintDataGeneratedSuccessfully");
        public static string FailedToGeneratePrintData => L.Get("Order_FailedToGeneratePrintData");
        public static string ReceiptPrintedSuccessfully => L.Get("Order_ReceiptPrintedSuccessfully");
        public static string FailedToPrintReceipt => L.Get("Order_FailedToPrintReceipt");
    }
    public static class Payment
    {
        public static string InvalidMethod => L.GetVi("Payment_InvalidMethod");
        public static string PublicTokenRequired => L.Get("Payment_PublicTokenRequired");
        public static string NotFound => L.Get("Payment_NotFound");
        public static string AlreadyCompleted => L.Get("Payment_AlreadyCompleted");
        public static string CannotCancel => L.Get("Payment_CannotCancel");
        public static string MockQrCreatedSuccessfully => L.Get("Payment_MockQrCreatedSuccessfully");
        public static string ResultLoaded => L.Get("Payment_ResultLoaded");
        public static string AlreadyMarkedAsPaid => L.Get("Payment_AlreadyMarkedAsPaid");
        public static string AlreadyMarkedAsFailed => L.Get("Payment_AlreadyMarkedAsFailed");
        public static string NotReadyToBeConfirmed => L.Get("Payment_NotReadyToBeConfirmed");
        public static string MarkedAsPaid => L.Get("Payment_MarkedAsPaid");
        public static string MarkedAsFailed => L.Get("Payment_MarkedAsFailed");
        public static string FailedToCreateLink => L.Get("Payment_FailedToCreateLink");
        public static string FailedToCancelLink => L.Get("Payment_FailedToCancelLink");
        public static string CancelledSuccessfully => L.Get("Payment_CancelledSuccessfully");
        public static string InvalidWebhookSignature => L.Get("Payment_InvalidWebhookSignature");
        public static string WebhookDataMismatch => L.Get("Payment_WebhookDataMismatch");
        public static string WebhookProcessed => L.Get("Payment_WebhookProcessed");
        public static string WebhookAlreadyProcessed => L.Get("Payment_WebhookAlreadyProcessed");
    }

    public static class Ingredient
    {
        public static string NotFound => L.GetVi("Ingredient_NotFound");
    }

    public static class Cart
    {
        public static string NotFound => L.GetVi("Cart_NotFound");
        public static string ItemNotFound => L.GetVi("Cart_ItemNotFound");
        public static string CustomizationNotFound => L.GetVi("Cart_CustomizationNotFound");
        public static string CustomizationOptionIdInvalid => L.GetVi("Cart_CustomizationOptionIdInvalid");
        public static string CustomNoteLength => L.GetVi("Cart_CustomNoteLength");
        public static string InvalidQuantity => L.GetVi("Cart_InvalidQuantity");
        public static string RequiredAddOnCustomization => L.GetVi("Cart_RequiredAddOnCustomization");
        public static string UpdatedSuccessfully => L.GetVi("Cart_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.GetVi("Cart_DeletedSuccessfully");
    }

    public static class ProductCategory
    {
        public static string CreatedSuccessfully => L.GetVi("ProductCategory_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.GetVi("ProductCategory_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.GetVi("ProductCategory_DeletedSuccessfully");
        public static string ListRetrievedSuccessfully => L.GetVi("ProductCategory_ListRetrievedSuccessfully");
        public static string NotFound => L.GetVi("ProductCategory_NotFound");
        public static string CodeAlreadyExists => L.GetVi("ProductCategory_CodeAlreadyExists");
        public static string CannotDeleteWhenHasProducts => L.GetVi("ProductCategory_CannotDeleteWhenHasProducts");
    }

    public static class CustomizationOption
    {
        public static string NotFound => L.GetVi("CustomizationOption_NotFound");
        public static string AlreadyExists => L.GetVi("CustomizationOption_AlreadyExists");
        public static string CreatedSuccessfully => L.GetVi("CustomizationOption_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.GetVi("CustomizationOption_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.GetVi("CustomizationOption_DeletedSuccessfully");
        public static string ListRetrievedSuccessfully => L.GetVi("CustomizationOption_ListRetrievedSuccessfully");
    }

    public static class WorkingHour
    {
        public static string NotFound => L.Get("WorkingHour_NotFound");
        public static string AssignedTimeInvalid => L.Get("WorkingHour_AssignedTimeInvalid");
        public static string ActualTimeInvalid => L.Get("WorkingHour_ActualTimeInvalid");
        public static string TimeConflict => L.Get("WorkingHour_TimeConflict");
        public static string RecalculateSuccess => L.Get("WorkingHour_RecalculateSuccess");
        public static string CannotDeleteWithActualTime => L.Get("WorkingHour_CannotDeleteWithActualTime");
        public static string CheckOutSuccess => L.Get("WorkingHour_CheckOutSuccess");
        public static string CheckInNotFound => L.Get("WorkingHour_CheckInNotFound");
        public static string CheckOutNotFound => L.Get("WorkingHour_CheckOutNotFound");
        public static string TimeInvalid => L.Get("WorkingHour_TimeInvalid");
    }

    public static class LeaveRequest
    {
        public static string EmployeeNotFound => L.Get("LeaveRequest_EmployeeNotFound");
        public static string InvalidDateRange => L.Get("LeaveRequest_InvalidDateRange");
        public static string OverlappingRequest => L.Get("LeaveRequest_OverlappingRequest");
        public static string NotFound => L.Get("LeaveRequest_NotFound");
        public static string InvalidStatusForReview => L.Get("LeaveRequest_InvalidStatusForReview");
        public static string InvalidTargetStatus => L.Get("LeaveRequest_InvalidTargetStatus");
    }

    public static class TimekeepingRequest
    {
        public static string EmployeeNotFound => L.Get("TimekeepingRequest_EmployeeNotFound");
        public static string InvalidProposedTime => L.Get("TimekeepingRequest_InvalidProposedTime");
        public static string DuplicateRequest => L.Get("TimekeepingRequest_DuplicateRequest");
        public static string NoWorkingHour => L.Get("TimekeepingRequest_NoWorkingHour");
        public static string NotFound => L.Get("TimekeepingRequest_NotFound");
        public static string InvalidStatusForReview => L.Get("TimekeepingRequest_InvalidStatusForReview");
        public static string InvalidTargetStatus => L.Get("TimekeepingRequest_InvalidTargetStatus");
        public static string InvalidAdjustedTime => L.Get("TimekeepingRequest_InvalidAdjustedTime");
    }

    public static class Vietmap
    {
        public static string KeywordRequired => L.Get("Vietmap_KeywordRequired");
        public static string KeywordMinLength => L.Get("Vietmap_KeywordMinLength");
        public static string RefIdRequired => L.Get("Vietmap_RefIdRequired");
        public static string LatLngRequired => L.Get("Vietmap_LatLngRequired");
        public static string PlaceNotFound => L.Get("Vietmap_PlaceNotFound");
        public static string FailedToGetPlaceDetails => L.Get("Vietmap_FailedToGetPlaceDetails");
        public static string ReverseLocationNotFound => L.Get("Vietmap_ReverseLocationNotFound");
        public static string FailedToGetReverseLocation => L.Get("Vietmap_FailedToGetReverseLocation");
        public static string SelectedLocationOutsideHoChiMinh => L.Get("Vietmap_SelectedLocationOutsideHoChiMinh");
        public static string FailedToGetGeocodeResults => L.Get("Vietmap_FailedToGetGeocodeResults");
    }

    public static class DashBoard
    {
        public static string DateRangeRequired => L.GetVi("Dashboard_DateRangeRequired");
        public static string InvalidDateRange => L.GetVi("Dashboard_InvalidDateRange");
    }

    public static class StoreOverview
    {
        public static string DateRangeRequired => L.GetVi("StoreOverview_DateRangeRequired");
        public static string InvalidDateRange => L.GetVi("StoreOverview_InvalidDateRange");
    }

}
