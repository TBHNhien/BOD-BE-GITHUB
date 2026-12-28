using Domain.Entities.Business;
using Domain.Entities.System;

namespace Application.Interfaces.Repositories.Business;

public interface IAopPlanRepository : IBaseRepository<AopPlan>
{
    /// <summary>Loads the full AOP plan (months, revenues, expenses, documents and file attachments) read-only.</summary>
    Task<AopPlan?> GetFullByCompanyAndYearAsync(string companyCode, int year, CancellationToken cancellationToken);

    /// <summary>Locks the AOP plan row for update inside a transaction and loads its full aggregate.</summary>
    Task<AopPlan?> GetForUpdateByCompanyAndYearAsync(string companyCode, int year, CancellationToken cancellationToken);

    /// <summary>Loads expense categories from company_expense_categories (optionally including historical inactive/deleted ones).</summary>
    Task<List<CompanyExpenseCategory>> GetExpenseCategoriesAsync(bool includeInactiveAndDeleted, CancellationToken cancellationToken);

    /// <summary>Lists attached documents of an AOP year, optionally filtered by month (1..12).</summary>
    Task<List<AopPlanDocument>> GetDocumentsAsync(string companyCode, int year, int? month, CancellationToken cancellationToken);

    /// <summary>Loads a tracked AOP document with its plan and file attachment.</summary>
    Task<AopPlanDocument?> GetDocumentForUpdateAsync(string companyCode, int year, ulong documentId, CancellationToken cancellationToken);

    /// <summary>Gets an idempotent upload batch for the given scope and operationId.</summary>
    Task<AopDocumentUploadBatch?> GetUploadBatchAsync(string companyCode, int year, int month, Guid operationId, CancellationToken cancellationToken);

    /// <summary>Tracks a new upload batch to be saved inside the active transaction.</summary>
    void AddUploadBatch(AopDocumentUploadBatch batch);

    /// <summary>Checks whether a fileId was staged for the given company and year.</summary>
    Task<bool> IsStagedFileForYearAsync(string companyCode, int year, ulong fileId, CancellationToken cancellationToken);

    /// <summary>Checks whether a fileId is already attached to an AOP document (excluding an optional documentId).</summary>
    Task<bool> IsFileAttachedAsync(ulong fileId, ulong? excludeDocumentId, CancellationToken cancellationToken);

    /// <summary>Loads a private AOP FileAttachment belonging to the given company and year (attached or staged).</summary>
    Task<FileAttachment?> GetFileAttachmentForYearAsync(string companyCode, int year, ulong fileId, CancellationToken cancellationToken);

    /// <summary>Removes an AOP document entity from the DbContext.</summary>
    void RemoveDocument(AopPlanDocument document);
}
