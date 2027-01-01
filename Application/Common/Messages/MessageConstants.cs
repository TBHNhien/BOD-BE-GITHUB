using Application.Common.Localization;
using System.Net;

namespace Application.Common.Constants;

public static class MessageConstants
{
    public static class MessageResponse
    {
        public static string Success => L.Get("MessageResponse_Success");
        public static string Fail => L.Get("MessageResponse_Fail");
    }

    public static class Http
    {
        public static string Error => L.Get("Http_Error");
        public static string RequestFailed => L.Get("Http_RequestFailed");
        public static string BadRequest => L.Get("Http_BadRequest");
        public static string Unauthorized => L.Get("Http_Unauthorized");
        public static string AuthenticationRequired => L.Get("Http_AuthenticationRequired");
        public static string Forbidden => L.Get("Http_Forbidden");
        public static string PermissionRequired => L.Get("Http_PermissionRequired");
        public static string NotFound => L.Get("Http_NotFound");
        public static string MethodNotAllowed => L.Get("Http_MethodNotAllowed");
        public static string Conflict => L.Get("Http_Conflict");
        public static string ContentTooLarge => L.Get("Http_ContentTooLarge");
        public static string UnsupportedMediaType => L.Get("Http_UnsupportedMediaType");
        public static string UnprocessableEntity => L.Get("Http_UnprocessableEntity");
        public static string TooManyRequests => L.Get("Http_TooManyRequests");
        public static string InternalServerError => L.Get("Http_InternalServerError");
        public static string DuplicateData => L.Get("Http_DuplicateData");

        public static string ErrorTitle(int statusCode) => (HttpStatusCode)statusCode switch
        {
            HttpStatusCode.BadRequest => BadRequest,
            HttpStatusCode.Unauthorized => Unauthorized,
            HttpStatusCode.Forbidden => Forbidden,
            HttpStatusCode.NotFound => NotFound,
            HttpStatusCode.MethodNotAllowed => MethodNotAllowed,
            HttpStatusCode.Conflict => Conflict,
            HttpStatusCode.RequestEntityTooLarge => ContentTooLarge,
            HttpStatusCode.UnsupportedMediaType => UnsupportedMediaType,
            HttpStatusCode.UnprocessableEntity => UnprocessableEntity,
            HttpStatusCode.TooManyRequests => TooManyRequests,
            HttpStatusCode.InternalServerError => InternalServerError,
            _ => Error
        };
    }

    public static class Validation
    {
        public static string Failed => L.Get("Validation_Failed");
        public static string PageOutOfRange => L.Get("Validation_PageOutOfRange");
        public static string DuplicateIndustryIds => L.Get("Validation_DuplicateIndustryIds");
        public static string ProjectSingleIndustry => L.Get("Validation_ProjectSingleIndustry");
        public static string InvalidDemoUrl => L.Get("Validation_InvalidDemoUrl");
        public static string DuplicatePartnerLinks => L.Get("Validation_DuplicatePartnerLinks");
        public static string DuplicateProductLinks => L.Get("Validation_DuplicateProductLinks");
        public static string InvalidPartnerSortBy => L.Get("Validation_InvalidPartnerSortBy");
        public static string InvalidProjectSortBy => L.Get("Validation_InvalidProjectSortBy");
        public static string InvalidSortDirection => L.Get("Validation_InvalidSortDirection");
        public static string FilesRequired => L.Get("Validation_FilesRequired");
        public static string NoNullCharacters(string field) => L.Get("Validation_NoNullCharacters", field);
        public static string FinanceAdjustmentNotesRequired => L.Get("Validation_FinanceAdjustmentNotesRequired");
        public static string InvalidCurrencyCode => L.Get("Validation_InvalidCurrencyCode");
    }

    public static class AuditLog
    {
        public static string DeletedLogs(int count) => L.Get("AuditLog_DeletedLogs", count);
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
        public static string UnsupportedGrantType => L.Get("Auth_UnsupportedGrantType");
        public static string IdentityServerUnavailable => L.Get("Auth_IdentityServerUnavailable");
        public static string LogoutFailed => L.Get("Auth_LogoutFailed");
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
        public static string ChangePasswordFailed => L.Get("User_ChangePasswordFailed");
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
        public static string SalutationInvalid => L.Get("User_SalutationInvalid");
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
        public static string NotFound => L.Get("Device_NotFound");
        public static string CodeAlreadyExists => L.Get("Device_CodeAlreadyExists");
        public static string CreatedSuccessfully => L.Get("Device_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("Device_UpdatedSuccessfully");
        public static string CreatedFailed => L.Get("Device_CreatedFailed");
        public static string UpdatedFailed => L.Get("Device_UpdatedFailed");
        public static string RetrievedSuccessfully => L.Get("Device_RetrievedSuccessfully");
        public static string ListRetrievedSuccessfully => L.Get("Device_ListRetrievedSuccessfully");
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
        public static string InvalidExtension(string fileName, string extensions) => L.Get("FileAttachment_InvalidExtension", fileName, extensions);
        public static string InvalidMimeType(string fileName) => L.Get("FileAttachment_InvalidMimeType", fileName);
        public static string UnsafeSvg(string fileName) => L.Get("FileAttachment_UnsafeSvg", fileName);
        public static string MimeTypeMismatch(string fileName) => L.Get("FileAttachment_MimeTypeMismatch", fileName);
        public static string ProcessedFiles(int count) => L.Get("FileAttachment_ProcessedFiles", count);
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
        public static string InvalidCursor => L.Get("Notification_InvalidCursor");
        public static string SystemCreatorName => L.Get("Notification_SystemCreatorName");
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

    public static class ProjectDossier
    {
        public static string CashMonthInvalid => L.Get("ProjectDossier_CashMonthInvalid");
        public static string CashMonthAmountRequired => L.Get("ProjectDossier_CashMonthAmountRequired");
        public static string CashMonthDuplicate => L.Get("ProjectDossier_CashMonthDuplicate");
        public static string CashMonthStartRequired => L.Get("ProjectDossier_CashMonthStartRequired");
        public static string CashMonthOutsidePhase => L.Get("ProjectDossier_CashMonthOutsidePhase");
        public static string CashMonthTotalsReadOnly => L.Get("ProjectDossier_CashMonthTotalsReadOnly");
        public static string FinancialTotalTooLarge => L.Get("ProjectDossier_FinancialTotalTooLarge");
        public static string GeneralFinanceFlagLocked => L.Get("ProjectDossier_GeneralFinanceFlagLocked");
        public static string GeneralFinanceAlreadyExists => L.Get("ProjectDossier_GeneralFinanceAlreadyExists");
        public static string GeneralFinanceNoProgress => L.Get("ProjectDossier_GeneralFinanceNoProgress");
        public static string ReportDateRequired => L.Get("ProjectDossier_ReportDateRequired");
        public static string MilestoneTypeInvalid => L.Get("ProjectDossier_MilestoneTypeInvalid");
        public static string MilestonesRequired => L.Get("ProjectDossier_MilestonesRequired");
        public static string MilestoneStatusInvalid => L.Get("ProjectDossier_MilestoneStatusInvalid");
        public static string FinancialGroupRequired => L.Get("ProjectDossier_FinancialGroupRequired");
        public static string DocumentFileRequired => L.Get("ProjectDossier_DocumentFileRequired");
        public static string DocumentFileImmutable => L.Get("ProjectDossier_DocumentFileImmutable");
        public static string DocumentTypeRequired => L.Get("ProjectDossier_DocumentTypeRequired");
        public static string DocumentPhaseInvalid => L.Get("ProjectDossier_DocumentPhaseInvalid");
        public static string UploadOperationConflict => L.Get("ProjectDossier_UploadOperationConflict");

        public static string PhaseOwnerNotFound => L.Get("ProjectDossier_PhaseOwnerNotFound");
        public static string ReopenForProgressRequired => L.Get("ProjectDossier_ReopenForProgressRequired");
        public static string UsePhaseAcceptanceAction => L.Get("ProjectDossier_UsePhaseAcceptanceAction");
        public static string PhaseAcceptanceDateReadOnly => L.Get("ProjectDossier_PhaseAcceptanceDateReadOnly");
        public static string ClosedProjectCorrectionPermission => L.Get("ProjectDossier_ClosedProjectCorrectionPermission");
        public static string ClosedProjectReasonRequired => L.Get("ProjectDossier_ClosedProjectReasonRequired");
        public static string ProjectNotFound => L.Get("ProjectDossier_ProjectNotFound");
        public static string ProjectChangedReload => L.Get("ProjectDossier_ProjectChangedReload");
        public static string UpdaterNotIdentified => L.Get("ProjectDossier_UpdaterNotIdentified");
        public static string UploadFileInvalid => L.Get("ProjectDossier_UploadFileInvalid");
        public static string OfficeFileInvalid => L.Get("ProjectDossier_OfficeFileInvalid");
        public static string ContractDedicatedActionsRequired => L.Get("ProjectDossier_ContractDedicatedActionsRequired");
        public static string ContractOwnerNotFound => L.Get("ProjectDossier_ContractOwnerNotFound");
        public static string DuplicatePhase => L.Get("ProjectDossier_DuplicatePhase");
        public static string ProjectFileNotFound => L.Get("ProjectDossier_ProjectFileNotFound");
        public static string FileContentNotFound => L.Get("ProjectDossier_FileContentNotFound");
        public static string Uncategorized => L.Get("ProjectDossier_Uncategorized");
        public static string AllTime => L.Get("ProjectDossier_AllTime");
        public static string MonthDisplay(int month, int year) => L.Get("ProjectDossier_MonthDisplay", month, year);
        public static string QuarterDisplay(int quarter, int year) => L.Get("ProjectDossier_QuarterDisplay", quarter, year);
        public static string YearDisplay(int year) => L.Get("ProjectDossier_YearDisplay", year);
        public static string ContractMissingWarning => L.Get("ProjectDossier_ContractMissingWarning");
        public static string AllocationIncompleteWarning => L.Get("ProjectDossier_AllocationIncompleteWarning");
        public static string DocumentEvidenceMissingWarning => L.Get("ProjectDossier_DocumentEvidenceMissingWarning");
        public static string ContractSignedCopyMissingWarning => L.Get("ProjectDossier_ContractSignedCopyMissingWarning");
        public static string PhaseOverdueWarning => L.Get("ProjectDossier_PhaseOverdueWarning");
        public static string NextActionOverdueWarning => L.Get("ProjectDossier_NextActionOverdueWarning");
        public static string ExpectedPaymentOverdueWarning => L.Get("ProjectDossier_ExpectedPaymentOverdueWarning");
        public static string FinanceStaleWarning => L.Get("ProjectDossier_FinanceStaleWarning");
        public static string BudgetExceededWarning => L.Get("ProjectDossier_BudgetExceededWarning");
        public static string DocumentNotFound => L.Get("ProjectDossier_DocumentNotFound");
        public static string SowNotLinkedToPhase => L.Get("ProjectDossier_SowNotLinkedToPhase");
        public static string AcceptanceDateInvalid => L.Get("ProjectDossier_AcceptanceDateInvalid");
        public static string AcceptanceContentRequired => L.Get("ProjectDossier_AcceptanceContentRequired");
        public static string AcceptanceSignedContractRequired => L.Get("ProjectDossier_AcceptanceSignedContractRequired");
        public static string OriginalAcceptanceUnavailable => L.Get("ProjectDossier_OriginalAcceptanceUnavailable");
        public static string ReopenPhaseForAcceptanceRequired => L.Get("ProjectDossier_ReopenPhaseForAcceptanceRequired");
        public static string PhaseStartBeforeAcceptanceRequired => L.Get("ProjectDossier_PhaseStartBeforeAcceptanceRequired");
        public static string PhaseAcceptedContentRequired => L.Get("ProjectDossier_PhaseAcceptedContentRequired");
        public static string AcceptanceValueKindMismatch => L.Get("ProjectDossier_AcceptanceValueKindMismatch");
        public static string AcceptedValueLabel => L.Get("ProjectDossier_AcceptedValueLabel");
        public static string PhaseSowRequired => L.Get("ProjectDossier_PhaseSowRequired");
        public static string AcceptanceSowInvalid => L.Get("ProjectDossier_AcceptanceSowInvalid");
        public static string BasisAddendumUnsigned => L.Get("ProjectDossier_BasisAddendumUnsigned");
        public static string MonetaryAcceptanceAllocationRequired => L.Get("ProjectDossier_MonetaryAcceptanceAllocationRequired");
        public static string AcceptedValueExceedsAllocation => L.Get("ProjectDossier_AcceptedValueExceedsAllocation");
        public static string AcceptanceNotPendingSignature => L.Get("ProjectDossier_AcceptanceNotPendingSignature");
        public static string AcceptanceVoidNotAllowed => L.Get("ProjectDossier_AcceptanceVoidNotAllowed");
        public static string AcceptanceReplacementNotAllowed => L.Get("ProjectDossier_AcceptanceReplacementNotAllowed");
        public static string AcceptanceOperationInvalid => L.Get("ProjectDossier_AcceptanceOperationInvalid");
        public static string AcceptedAllocationInvalid => L.Get("ProjectDossier_AcceptedAllocationInvalid");
        public static string AddendumSignedContractRequired => L.Get("ProjectDossier_AddendumSignedContractRequired");
        public static string AddendumEffectiveDateRequired => L.Get("ProjectDossier_AddendumEffectiveDateRequired");
        public static string AddendumChangeTypeRequired => L.Get("ProjectDossier_AddendumChangeTypeRequired");
        public static string AddendumChangeSummaryRequired => L.Get("ProjectDossier_AddendumChangeSummaryRequired");
        public static string AddendumValueDeltaMustBeZero => L.Get("ProjectDossier_AddendumValueDeltaMustBeZero");
        public static string AddendumTaxDeltaNotAllowed => L.Get("ProjectDossier_AddendumTaxDeltaNotAllowed");
        public static string AddendumExpiryDateRequired => L.Get("ProjectDossier_AddendumExpiryDateRequired");
        public static string AddendumPaymentTermsRequired => L.Get("ProjectDossier_AddendumPaymentTermsRequired");
        public static string AddendumPhasesRequired => L.Get("ProjectDossier_AddendumPhasesRequired");
        public static string WholeProjectPhasesNotAllowed => L.Get("ProjectDossier_WholeProjectPhasesNotAllowed");
        public static string OriginalAddendumUnavailable => L.Get("ProjectDossier_OriginalAddendumUnavailable");
        public static string ReplacementEffectiveDateMustMatch => L.Get("ProjectDossier_ReplacementEffectiveDateMustMatch");
        public static string DocumentNotPendingSignature => L.Get("ProjectDossier_DocumentNotPendingSignature");
        public static string AddendumVoidNotAllowed => L.Get("ProjectDossier_AddendumVoidNotAllowed");
        public static string AddendumHasDependents => L.Get("ProjectDossier_AddendumHasDependents");
        public static string AddendumReplacementNotAllowed => L.Get("ProjectDossier_AddendumReplacementNotAllowed");
        public static string AddendumOperationInvalid => L.Get("ProjectDossier_AddendumOperationInvalid");
        public static string ProjectNotClosed => L.Get("ProjectDossier_ProjectNotClosed");
        public static string ContractValueRequired => L.Get("ProjectDossier_ContractValueRequired");
        public static string ContractNumberRequired => L.Get("ProjectDossier_ContractNumberRequired");
        public static string ContractNameRequired => L.Get("ProjectDossier_ContractNameRequired");
        public static string ContractDraftTransitionNotAllowed => L.Get("ProjectDossier_ContractDraftTransitionNotAllowed");
        public static string ContractAlreadySigned => L.Get("ProjectDossier_ContractAlreadySigned");
        public static string ContractEffectiveDateNotReached => L.Get("ProjectDossier_ContractEffectiveDateNotReached");
        public static string ContractDateOrderInvalid => L.Get("ProjectDossier_ContractDateOrderInvalid");
        public static string UpdatingUserNotIdentified => L.Get("ProjectDossier_UpdatingUserNotIdentified");
        public static string CorrectionPermissionRequired => L.Get("ProjectDossier_CorrectionPermissionRequired");
        public static string ProjectUpdatedReload => L.Get("ProjectDossier_ProjectUpdatedReload");
        public static string MainContractRequired => L.Get("ProjectDossier_MainContractRequired");
        public static string AddendumNotFound => L.Get("ProjectDossier_AddendumNotFound");
        public static string SowNotFound => L.Get("ProjectDossier_SowNotFound");
        public static string SowVersionNotFound => L.Get("ProjectDossier_SowVersionNotFound");
        public static string AcceptanceNotFound => L.Get("ProjectDossier_AcceptanceNotFound");
        public static string PhaseNotFound => L.Get("ProjectDossier_PhaseNotFound");
        public static string OwnerNotFound => L.Get("ProjectDossier_OwnerNotFound");
        public static string DocumentNumberUsed => L.Get("ProjectDossier_DocumentNumberUsed");
        public static string DocumentNumberRequired => L.Get("ProjectDossier_DocumentNumberRequired");
        public static string DraftDocumentRequired => L.Get("ProjectDossier_DraftDocumentRequired");
        public static string DraftSowVersionRequired => L.Get("ProjectDossier_DraftSowVersionRequired");
        public static string DocumentCannotBeSigned => L.Get("ProjectDossier_DocumentCannotBeSigned");
        public static string SignedDateInvalid => L.Get("ProjectDossier_SignedDateInvalid");
        public static string EvidenceRequired => L.Get("ProjectDossier_EvidenceRequired");
        public static string AmountInvalid(string name) => L.Get("ProjectDossier_AmountInvalid", name);
        public static string AdjustedContractValueLabel => L.Get("ProjectDossier_AdjustedContractValueLabel");
        public static string AdjustedTaxAmountLabel => L.Get("ProjectDossier_AdjustedTaxAmountLabel");
        public static string ContractBelowAcceptedValue => L.Get("ProjectDossier_ContractBelowAcceptedValue");
        public static string ReopenForScopeRequired => L.Get("ProjectDossier_ReopenForScopeRequired");
        public static string CorrectionReasonRequired => L.Get("ProjectDossier_CorrectionReasonRequired");
        public static string PrivateFileProjectMismatch => L.Get("ProjectDossier_PrivateFileProjectMismatch");
        public static string ConfirmedContractFileRemovalNotAllowed => L.Get("ProjectDossier_ConfirmedContractFileRemovalNotAllowed");
        public static string ContractFileNotAttached => L.Get("ProjectDossier_ContractFileNotAttached");
        public static string FileAlreadyAttached => L.Get("ProjectDossier_FileAlreadyAttached");
        public static string AddendumFileNotAttached => L.Get("ProjectDossier_AddendumFileNotAttached");
        public static string SowVersionFileNotAttached => L.Get("ProjectDossier_SowVersionFileNotAttached");
        public static string AcceptanceFileNotAttached => L.Get("ProjectDossier_AcceptanceFileNotAttached");
        public static string DocumentKindInvalid => L.Get("ProjectDossier_DocumentKindInvalid");
        public static string LockedDocumentFileRoleInvalid => L.Get("ProjectDossier_LockedDocumentFileRoleInvalid");
        public static string FinanceUpdateFieldRequired => L.Get("ProjectDossier_FinanceUpdateFieldRequired");
        public static string ExpectedPaymentPairRequired => L.Get("ProjectDossier_ExpectedPaymentPairRequired");
        public static string AllocationPhaseSetInvalid => L.Get("ProjectDossier_AllocationPhaseSetInvalid");
        public static string AllocatedValueLabel => L.Get("ProjectDossier_AllocatedValueLabel");
        public static string AllocationBelowAcceptedValue => L.Get("ProjectDossier_AllocationBelowAcceptedValue");
        public static string AllocationExceedsCurrentContract => L.Get("ProjectDossier_AllocationExceedsCurrentContract");
        public static string AcceptedProjectAllocationInvalid => L.Get("ProjectDossier_AcceptedProjectAllocationInvalid");
        public static string PhaseNotAccepted => L.Get("ProjectDossier_PhaseNotAccepted");
        public static string FinalAcceptanceRequired => L.Get("ProjectDossier_FinalAcceptanceRequired");
        public static string PhaseAcceptanceStateInvalid => L.Get("ProjectDossier_PhaseAcceptanceStateInvalid");
        public static string AcceptanceBeforeCompletion => L.Get("ProjectDossier_AcceptanceBeforeCompletion");
        public static string CurrentSowCoverageRequired => L.Get("ProjectDossier_CurrentSowCoverageRequired");
        public static string ReallocationRequired => L.Get("ProjectDossier_ReallocationRequired");
        public static string AddendumNotEffectiveWarning => L.Get("ProjectDossier_AddendumNotEffectiveWarning");
        public static string AllocationPhasesIncomplete => L.Get("ProjectDossier_AllocationPhasesIncomplete");
        public static string AllocationLabel => L.Get("ProjectDossier_AllocationLabel");
        public static string AllocationLessThanAccepted => L.Get("ProjectDossier_AllocationLessThanAccepted");
        public static string AllocationExceedsContract => L.Get("ProjectDossier_AllocationExceedsContract");
        public static string ConfirmedSowNumberLocked => L.Get("ProjectDossier_ConfirmedSowNumberLocked");
        public static string SowDraftAlreadyExists => L.Get("ProjectDossier_SowDraftAlreadyExists");
        public static string SowDateOrderInvalid => L.Get("ProjectDossier_SowDateOrderInvalid");
        public static string ReopenAffectedPhasesRequired => L.Get("ProjectDossier_ReopenAffectedPhasesRequired");
        public static string SowRequired => L.Get("ProjectDossier_SowRequired");
        public static string ConfirmedSowDeletionNotAllowed => L.Get("ProjectDossier_ConfirmedSowDeletionNotAllowed");
        public static string SowVersionCannotBeConfirmed => L.Get("ProjectDossier_SowVersionCannotBeConfirmed");
        public static string SowSignedContractRequired => L.Get("ProjectDossier_SowSignedContractRequired");
        public static string SowContentRequired => L.Get("ProjectDossier_SowContentRequired");
        public static string ConfirmationDetailsInvalid => L.Get("ProjectDossier_ConfirmationDetailsInvalid");
        public static string OtherConfirmationDescriptionRequired => L.Get("ProjectDossier_OtherConfirmationDescriptionRequired");
        public static string CurrentSowVersionChanged => L.Get("ProjectDossier_CurrentSowVersionChanged");
        public static string CancelledPhaseScopeNotAllowed => L.Get("ProjectDossier_CancelledPhaseScopeNotAllowed");
        public static string SowVersionNotPendingConfirmation => L.Get("ProjectDossier_SowVersionNotPendingConfirmation");
        public static string SowDraftCancellationNotAllowed => L.Get("ProjectDossier_SowDraftCancellationNotAllowed");
        public static string CurrentSowVersionRequired => L.Get("ProjectDossier_CurrentSowVersionRequired");
        public static string SowVersionHasAcceptance => L.Get("ProjectDossier_SowVersionHasAcceptance");
        public static string SowOperationInvalid => L.Get("ProjectDossier_SowOperationInvalid");
        public static string RevisionMismatch => L.Get("ProjectDossier_RevisionMismatch");
    }

    public static class CompanyExpense
    {
        public static string CommissionNotManual => L.Get("CompanyExpense_CommissionNotManual");
    }

    public static class Project
    {
        public static string CommissionStartDateRequired => L.Get("Project_CommissionStartDateRequired");
        public static string CommissionPercentContractValueRequired => L.Get("Project_CommissionPercentContractValueRequired");
        public static string NotFound => L.Get("Project_NotFound");
        public static string AlreadyExists => L.Get("Project_AlreadyExists");
        public static string IndustryNotFound => L.Get("Project_IndustryNotFound");
        public static string PartnerNotFound => L.Get("Project_PartnerNotFound");
        public static string CustomerRequired => L.Get("Project_CustomerRequired");
        public static string CustomerInvalid => L.Get("Project_CustomerInvalid");
        public static string LegacyProductLinksReadOnly => L.Get("Project_LegacyProductLinksReadOnly");
        public static string SaasSubscriptionNotFound => L.Get("Project_SaasSubscriptionNotFound");
        public static string SaasSubscriptionCustomerMismatch => L.Get("Project_SaasSubscriptionCustomerMismatch");
        public static string SaasSubscriptionAssignedElsewhere => L.Get("Project_SaasSubscriptionAssignedElsewhere");
        public static string UnlinkSaasSubscriptionsBeforeCustomerChange => L.Get("Project_UnlinkSaasSubscriptionsBeforeCustomerChange");
        public static string DuplicateSaasSubscriptionIds => L.Get("Project_DuplicateSaasSubscriptionIds");
        public static string CustomerLocked => L.Get("Project_CustomerLocked");
        public static string ProjectActivationRequirements => L.Get("Project_ProjectActivationRequirements");
        public static string AcceptanceContractRequired => L.Get("Project_AcceptanceContractRequired");
        public static string AcceptancePhasesRequired => L.Get("Project_AcceptancePhasesRequired");
        public static string AcceptedProjectPhaseLocked => L.Get("Project_AcceptedProjectPhaseLocked");
        public static string CancelledPhaseFinanceNotFound => L.Get("Project_CancelledPhaseFinanceNotFound");
        public static string CancelledPhaseAllocationOnly => L.Get("Project_CancelledPhaseAllocationOnly");
        public static string InitialFinanceRetired => L.Get("Project_InitialFinanceRetired");
        public static string ContractRequired => L.Get("Project_ContractRequired");
        public static string ContractSignedDateRequired => L.Get("Project_ContractSignedDateRequired");
        public static string ContractDraftConflict => L.Get("Project_ContractDraftConflict");
        public static string ContractCurrencyLocked => L.Get("Project_ContractCurrencyLocked");
        public static string PhaseNotFound => L.Get("Project_PhaseNotFound");
        public static string PhaseConflict => L.Get("Project_PhaseConflict");
        public static string PhaseInitialStatus => L.Get("Project_PhaseInitialStatus");
        public static string PhaseStatusTransition => L.Get("Project_PhaseStatusTransition");
        public static string PhaseProgressLocked => L.Get("Project_PhaseProgressLocked");
        public static string PhaseDeleteConflict => L.Get("Project_PhaseDeleteConflict");
        public static string ExpectedPaymentPairRequired => L.Get("Project_ExpectedPaymentPairRequired");
        public static string PhaseFinanceRecordedAt => L.Get("Project_PhaseFinanceRecordedAt");
        public static string AllocationExceedsContract => L.Get("Project_AllocationExceedsContract");
        public static string AllocationIncomplete => L.Get("Project_AllocationIncomplete");
        public static string RollupPrecisionExceeded => L.Get("Project_RollupPrecisionExceeded");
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
        public static string PrimaryCustomerInUse => L.Get("Partner_PrimaryCustomerInUse");
        public static string NotFound => L.Get("Partner_NotFound");
        public static string AlreadyExists => L.Get("Partner_AlreadyExists");
        public static string CreatedSuccessfully => L.Get("Partner_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("Partner_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("Partner_DeletedSuccessfully");
        public static string ProvinceNotFound => L.Get("Partner_ProvinceNotFound");
        public static string DigitalTransformationProvinceRequired => L.Get("Partner_DigitalTransformationProvinceRequired");
    }

    public static class SaasCategory
    {
        public static string Required => L.Get("SaasCategory_Required");
        public static string NotFoundOrInactive => L.Get("SaasCategory_NotFoundOrInactive");
    }

    public static class DigitalTransformation
    {
        public static string InvalidProvinceId => L.Get("DigitalTransformation_InvalidProvinceId");
        public static string ConflictingPeriodFilters => L.Get("DigitalTransformation_ConflictingPeriodFilters");
        public static string FromAfterTo => L.Get("DigitalTransformation_FromAfterTo");
        public static string InvalidYear => L.Get("DigitalTransformation_InvalidYear");
        public static string InvalidQuarter => L.Get("DigitalTransformation_InvalidQuarter");
        public static string YearRequiredForQuarter => L.Get("DigitalTransformation_YearRequiredForQuarter");
    }

    public static class Crm
    {
        public static string CustomerRequired => L.Get("Crm_CustomerRequired");
        public static string CustomerInvalid => L.Get("Crm_CustomerInvalid");
        public static string CompanyNameRequired => L.Get("Crm_CompanyNameRequired");
        public static string InvalidNeedDescription => L.Get("Crm_InvalidNeedDescription");
        public static string LeadNotFound => L.Get("Crm_LeadNotFound");
        public static string LeadAlreadyConverted => L.Get("Crm_LeadAlreadyConverted");
        public static string LeadDisqualifiedCannotConvert => L.Get("Crm_LeadDisqualifiedCannotConvert");
        public static string LeadUseConvertEndpoint => L.Get("Crm_LeadUseConvertEndpoint");
        public static string LeadCodeConflict => L.Get("Crm_LeadCodeConflict");
        public static string OpportunityNotFound => L.Get("Crm_OpportunityNotFound");
        public static string OpportunityAlreadyClosed => L.Get("Crm_OpportunityAlreadyClosed");
        public static string OpportunityMustStartOpen => L.Get("Crm_OpportunityMustStartOpen");
        public static string OpportunityCodeConflict => L.Get("Crm_OpportunityCodeConflict");
        public static string ProjectAlreadyLinked => L.Get("Crm_ProjectAlreadyLinked");
        public static string SaasProductRequiredOnCloseWon => L.Get("Crm_SaasProductRequiredOnCloseWon");
        public static string SaasSubscriptionNotFound => L.Get("Crm_SaasSubscriptionNotFound");
        public static string SaasSubscriptionAlreadyLinked => L.Get("Crm_SaasSubscriptionAlreadyLinked");
        public static string SaasCategoryProductMismatch => L.Get("Crm_SaasCategoryProductMismatch");
        public static string SaasCannotLinkProject => L.Get("Crm_SaasCannotLinkProject");
        public static string SaasCommissionRequiresWonDeal => L.Get("Crm_SaasCommissionRequiresWonDeal");
        public static string SaasEndDateBeforeStartDate => L.Get("Crm_SaasEndDateBeforeStartDate");
        public static string OpportunityLinkedProjectCannotDelete => L.Get("Crm_OpportunityLinkedProjectCannotDelete");
        public static string OpportunityDatesRequired => L.Get("Crm_OpportunityDatesRequired");
        public static string OpportunityClosedAtRequiresClosedStage => L.Get("Crm_OpportunityClosedAtRequiresClosedStage");
        public static string OpportunityClosedAtRequired => L.Get("Crm_OpportunityClosedAtRequired");
        public static string OpportunityCreatedAtRequired => L.Get("Crm_OpportunityCreatedAtRequired");
        public static string OpportunityClosedAtBeforeCreatedAt => L.Get("Crm_OpportunityClosedAtBeforeCreatedAt");
        public static string LeadCreatedAtRequired => L.Get("Crm_LeadCreatedAtRequired");
        public static string LeadDatesRequired => L.Get("Crm_LeadDatesRequired");
        public static string LeadConvertedAtRequiresConvertedStatus => L.Get("Crm_LeadConvertedAtRequiresConvertedStatus");
        public static string LeadConvertedAtRequired => L.Get("Crm_LeadConvertedAtRequired");
        public static string LeadConvertedAtBeforeCreatedAt => L.Get("Crm_LeadConvertedAtBeforeCreatedAt");
        public static string LeadConvertedAtAfterClosedAt => L.Get("Crm_LeadConvertedAtAfterClosedAt");
        public static string LeadCreatedAtAfterOpportunity => L.Get("Crm_LeadCreatedAtAfterOpportunity");
        public static string DateOutOfRange => L.Get("Crm_DateOutOfRange");
    }

    public static class AccountingDocument
    {
        public static string HasChildren => L.Get("AccountingDocument_HasChildren");
    }

    public static class Document
    {
        public static string FolderNotFound => L.Get("Document_FolderNotFound");
        public static string FolderInactive => L.Get("Document_FolderInactive");
        public static string FolderCodeConflict => L.Get("Document_FolderCodeConflict");
        public static string FolderAccessDenied => L.Get("Document_FolderAccessDenied");
        public static string FolderParentInvalid => L.Get("Document_FolderParentInvalid");
        public static string FolderCycleDetected => L.Get("Document_FolderCycleDetected");
        public static string FolderHasChildren => L.Get("Document_FolderHasChildren");
        public static string FolderHasDocuments => L.Get("Document_FolderHasDocuments");
        public static string NotFound => L.Get("Document_NotFound");
        public static string AccessDenied => L.Get("Document_AccessDenied");
        public static string AccessLevelExceedsUser => L.Get("Document_AccessLevelExceedsUser");
        public static string FileRequired => L.Get("Document_FileRequired");
        public static string FileInvalidType => L.Get("Document_FileInvalidType");
        public static string FileInvalidContent => L.Get("Document_FileInvalidContent");
        public static string FileTooLarge => L.Get("Document_FileTooLarge");
        public static string SharePointNotConfigured => L.Get("Document_SharePointNotConfigured");
        public static string SharePointSyncRunning => L.Get("Document_SharePointSyncRunning");
        public static string SharePointSyncFailed => L.Get("Document_SharePointSyncFailed");
        public static string SharePointFileReplaceNotAllowed => L.Get("Document_SharePointFileReplaceNotAllowed");
    }

    public static class Product
    {
        public static string IndustryNotFound => L.Get("Product_IndustryNotFound");
        public static string NotFound => L.Get("Product_NotFound");
        public static string OutOfStock => L.Get("Product_OutOfStock");
        public static string Discontinued => L.Get("Product_Discontinued");
        public static string Unavailable => L.Get("Product_Unavailable");
        public static string AlreadyExists => L.Get("Product_AlreadyExists");
        public static string CreatedSuccessfully => L.Get("Product_CreatedSuccessfully");
        public static string CreatedFailed => L.Get("Product_CreatedFailed");
        public static string SlugAlreadyExists => L.Get("Product_SlugAlreadyExists");
        public static string UpdatedSuccessfully => L.Get("Product_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("Product_DeletedSuccessfully");
        public static string CannotUpdateWhenHasOrderItems => L.Get("Product_CannotUpdateWhenHasOrderItems");
        public static string CannotDeleteWhenHasOrderItems => L.Get("Product_CannotDeleteWhenHasOrderItems");
        public static string AddOnCustomizationRequiresCustomizableBase => L.Get("Product_AddOnCustomizationRequiresCustomizableBase");
        public static string HaveNoChaBoOptionWithCustomizableBase => L.Get("Product_HaveNoChaBoOptionWithCustomizableBase");
        public static string CategoryNotFound => L.Get("Product_CategoryNotFound");
        public static string InvalidCustomizationConfiguration => L.Get("Product_InvalidCustomizationConfiguration");
        public static string CannotActivateWhenCategoryInactive => L.Get("Product_CannotActivateWhenCategoryInactive");
    }

    public static class AiChat
    {
        public static string Failed => L.Get("AiChat_Failed");
        public static string Unavailable => L.Get("AiChat_Unavailable");
        public static string Timeout => L.Get("AiChat_Timeout");
        public static string RateLimited => L.Get("AiChat_RateLimited");
        public static string ImageRequired => L.Get("AiChat_ImageRequired");
        public static string ImageTooLarge => L.Get("AiChat_ImageTooLarge");
        public static string InvalidImage => L.Get("AiChat_InvalidImage");
        public static string ConversationNotFound => L.Get("AiChat_ConversationNotFound");
        public static string ConversationRenamed => L.Get("AiChat_ConversationRenamed");
        public static string ConversationDeleted => L.Get("AiChat_ConversationDeleted");
    }

    public static class Store
    {
        public static string NotFound => L.Get("Store_NotFound");
        public static string AlreadyExists => L.Get("Store_AlreadyExists");
        public static string NameAlreadyExists => L.Get("Store_NameAlreadyExists");
        public static string AddressAlreadyExists => L.Get("Store_AddressAlreadyExists");

        public static string CreatedSuccessfully => L.Get("Store_CreatedSuccessfully");
        public static string CreatedFailed => L.Get("Store_CreatedFailed");

        public static string UpdatedSuccessfully => L.Get("Store_UpdatedSuccessfully");
        public static string UpdatedFailed => L.Get("Store_UpdatedFailed");

        public static string DeletedSuccessfully => L.Get("Store_DeletedSuccessfully");
        public static string DeletedFailed => L.Get("Store_DeletedFailed");

        public static string InvalidOpenCloseTime => L.Get("Store_InvalidOpenCloseTime");

        public static string ProvinceNotFound => L.Get("Store_ProvinceNotFound");
        public static string WardNotFound => L.Get("Store_WardNotFound");

        public static string NameRequired => L.Get("Store_NameRequired");
        public static string NameMaxLength => L.Get("Store_NameMaxLength");

        public static string CodeRequired => L.Get("Store_CodeRequired");
        public static string CodeMaxLength => L.Get("Store_CodeMaxLength");
        public static string CodeAlreadyExists => L.Get("Store_CodeAlreadyExists");

        public static string AddressRequired => L.Get("Store_AddressRequired");
        public static string AddressMaxLength => L.Get("Store_AddressMaxLength");

        public static string PhoneNumberRequired => L.Get("Store_PhoneNumberRequired");
        public static string InvalidPhoneNumber => L.Get("Store_InvalidPhoneNumber");

        public static string LatitudeInvalid => L.Get("Store_LatitudeInvalid");
        public static string LongitudeInvalid => L.Get("Store_LongitudeInvalid");

        public static string StoreNotFound => L.Get("Store_NotFound");
        public static string StoreAlreadyDeleted => L.Get("Store_AlreadyDeleted");
        public static string StoreDeletedSuccessfully => L.Get("Store_DeletedSuccessfully");

        public static string AlreadyDeleted => L.Get("Store_AlreadyDeleted");
        public static string OpenTimeRequired => L.Get("Store_OpenTimeRequired");
        public static string CloseTimeRequired => L.Get("Store_CloseTimeRequired");

    }

    public static class Order
    {
        public static string NotFound => L.Get("Order_NotFound");
        public static string CodeRequired => L.Get("Order_CodeRequired");
        public static string CreatedSuccessfully => L.Get("Order_CreatedSuccessfully");
        public static string StatusUpdatedSuccessfully => L.Get("Order_StatusUpdatedSuccessfully");
        public static string CustomerNameRequired => L.Get("Order_CustomerNameRequired");
        public static string CustomerPhoneRequired => L.Get("Order_CustomerPhoneRequired");
        public static string InvalidProvince => L.Get("Order_InvalidProvince");
        public static string InvalidWard => L.Get("Order_InvalidWard");
        public static string InvalidCheckoutData => L.Get("Order_InvalidCheckoutData");
        public static string DeliveryAddressRequired => L.Get("Order_DeliveryAddressRequired");
        public static string DeliveryTypeInvalid => L.Get("Order_DeliveryTypeInvalid");
        public static string InvalidScheduledAt => L.Get("Order_InvalidScheduledAt");
        public static string InvalidItems => L.Get("Order_InvalidItems");
        public static string MaxItemsPerOrder => L.Get("Order_MaxItemsPerOrder");
        public static string DeliveryFeeInvalid => L.Get("Order_DeliveryFeeInvalid");
        public static string DiscountAmountInvalid => L.Get("Order_DiscountAmountInvalid");
        public static string ProductIdInvalid => L.Get("Order_ProductIdInvalid");
        public static string QuantityInvalid => L.Get("Order_QuantityInvalid");
        public static string CustomizationOptionIdInvalid => L.Get("Order_CustomizationOptionIdInvalid");
        public static string PhoneAndOrderCodeRequired => L.Get("Order_PhoneAndOrderCodeRequired");
        public static string TrackingTokenRequired => L.Get("Order_TrackingTokenRequired");
        public static string PaymentTokenRequired => L.Get("Order_PaymentTokenRequired");
        public static string LookupFound => L.Get("Order_LookupFound");
        public static string TrackingLoaded => L.Get("Order_TrackingLoaded");
        public static string ResultLoaded => L.Get("Order_ResultLoaded");
        public static string CustomerNameAndPhoneRequired => L.Get("Order_CustomerNameAndPhoneRequired");
        public static string ScheduledTimeRequired => L.Get("Order_ScheduledTimeRequired");

        public static string EmailNotNull = L.Get("Order_EmailIsRequired");
        public static string EmailMustBeFrom5To100Characters = L.Get("Order_EmailMustBeFrom5To100Characters");
        public static string EmailNotValid = L.Get("Order_EmailNotValid");
        public static string ScheduledSlotInvalidFormat = L.Get("Order_ScheduledSlotInvalidFormat");
        public static string CustomerNameTooLong = L.Get("Order_CustomerNameTooLong");
        public static string CustomerPhoneInvalid = L.Get("Order_CustomerPhoneInvalid");
        public static string CustomerNameTooShort = L.Get("Order_CustomerNameTooShort");
        public static string InvalidStatusTransition = L.Get("Order_InvalidStatusTransition");
        public static string AlreadyCompletedOrCancelled = L.Get("Order_AlreadyCompletedOrCancelled");
        public static string OnlyPaidOrdersCanAdvance = L.Get("Order_OnlyPaidOrdersCanAdvance");
        public static string NoFurtherAdvanceStep = L.Get("Order_NoFurtherAdvanceStep");
        public static string RevealTimeNotReached = L.Get("Order_RevealTimeNotReached");
        public static string StoreRequired => L.Get("Order_StoreRequired");
        public static string StoreCurrentlyClosed => L.Get("Order_StoreCurrentlyClosed");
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
        public static string InvalidMethod => L.Get("Payment_InvalidMethod");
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
        public static string NotFound => L.Get("Ingredient_NotFound");
    }

    public static class Cart
    {
        public static string NotFound => L.Get("Cart_NotFound");
        public static string ItemNotFound => L.Get("Cart_ItemNotFound");
        public static string CustomizationNotFound => L.Get("Cart_CustomizationNotFound");
        public static string CustomizationOptionIdInvalid => L.Get("Cart_CustomizationOptionIdInvalid");
        public static string CustomNoteLength => L.Get("Cart_CustomNoteLength");
        public static string InvalidQuantity => L.Get("Cart_InvalidQuantity");
        public static string RequiredAddOnCustomization => L.Get("Cart_RequiredAddOnCustomization");
        public static string UpdatedSuccessfully => L.Get("Cart_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("Cart_DeletedSuccessfully");
    }

    public static class ProductCategory
    {
        public static string CreatedSuccessfully => L.Get("ProductCategory_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("ProductCategory_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("ProductCategory_DeletedSuccessfully");
        public static string ListRetrievedSuccessfully => L.Get("ProductCategory_ListRetrievedSuccessfully");
        public static string NotFound => L.Get("ProductCategory_NotFound");
        public static string CodeAlreadyExists => L.Get("ProductCategory_CodeAlreadyExists");
        public static string CannotDeleteWhenHasProducts => L.Get("ProductCategory_CannotDeleteWhenHasProducts");
    }

    public static class CustomizationOption
    {
        public static string NotFound => L.Get("CustomizationOption_NotFound");
        public static string AlreadyExists => L.Get("CustomizationOption_AlreadyExists");
        public static string CreatedSuccessfully => L.Get("CustomizationOption_CreatedSuccessfully");
        public static string UpdatedSuccessfully => L.Get("CustomizationOption_UpdatedSuccessfully");
        public static string DeletedSuccessfully => L.Get("CustomizationOption_DeletedSuccessfully");
        public static string ListRetrievedSuccessfully => L.Get("CustomizationOption_ListRetrievedSuccessfully");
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
        public static string DateRangeRequired => L.Get("Dashboard_DateRangeRequired");
        public static string InvalidDateRange => L.Get("Dashboard_InvalidDateRange");
    }

    public static class StoreOverview
    {
        public static string DateRangeRequired => L.Get("StoreOverview_DateRangeRequired");
        public static string InvalidDateRange => L.Get("StoreOverview_InvalidDateRange");
    }

}
