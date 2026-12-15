using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.GetAccountingDocuments;

public record GetAccountingDocumentsQuery(
    int? Year = null,
    ulong? CategoryId = null,
    AccountingDocumentStatus? Status = null,
    string? Search = null,
    bool RootOnly = false,
    ulong? ParentDocumentId = null) : IRequest<AppResponse<List<AccountingDocumentListItemResponse>>>;
