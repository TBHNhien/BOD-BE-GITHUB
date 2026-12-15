using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.AccountingDocuments.Commands.CreateAccountingDocument;

public class CreateAccountingDocumentCommand : IRequest<AppResponse<AccountingDocumentResponse>>
{
    public ulong? ParentDocumentId { get; set; }
    public ulong CategoryId { get; set; }
    public int Year { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? PeriodLabel { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public AccountingDocumentStatus Status { get; set; } = AccountingDocumentStatus.RECONCILING;
    public bool? AllowAiRead { get; set; }
    public IFormFile File { get; set; } = null!;
}
