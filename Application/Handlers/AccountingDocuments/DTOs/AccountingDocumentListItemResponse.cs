using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.AccountingDocuments.DTOs;

public class AccountingDocumentListItemResponse : AccountingDocumentResponse
{
    public bool HasChildren { get; set; }

    public static AccountingDocumentListItemResponse From(AccountingDocument entity, bool hasChildren)
    {
        var response = AccountingDocumentResponse.From(entity).Adapt<AccountingDocumentListItemResponse>();
        response.HasChildren = hasChildren;
        return response;
    }
}
