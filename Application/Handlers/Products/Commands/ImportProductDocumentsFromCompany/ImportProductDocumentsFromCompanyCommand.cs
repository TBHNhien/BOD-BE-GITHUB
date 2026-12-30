using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.ImportProductDocumentsFromCompany;

public class ImportProductDocumentsFromCompanyItem
{
    public ulong CompanyDocumentId { get; set; }
    public string? DisplayName { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public string? Notes { get; set; }
    public bool? AllowAiRead { get; set; }
}

public class ImportProductDocumentsFromCompanyCommand : IRequest<AppResponse<List<ProductDocumentResponse>>>
{
    [JsonIgnore]
    public ulong ProductId { get; set; }

    public ProductDocumentType Type { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public bool AllowAiRead { get; set; } = true;
    public List<ImportProductDocumentsFromCompanyItem> Items { get; set; } = [];
}
