using Application.Common.Models;
using Application.Handlers.AccountingDocumentCategories.DTOs;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Commands.CreateAccountingDocumentCategory;

public class CreateAccountingDocumentCategoryCommand : IRequest<AppResponse<AccountingDocumentCategoryResponse>>
{
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public void ApplyTo(AccountingDocumentCategory entity)
    {
        entity.Name = Name.Trim();
        entity.SortOrder = SortOrder;
        entity.IsActive = IsActive;
    }
}
