using System.Text.Json.Serialization;
using Application.Common.Models;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Commands.UpdateAccountingDocumentCategory;

public class UpdateAccountingDocumentCategoryCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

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
