using System.Net;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.DeleteCrmLead;

public class DeleteCrmLeadCommandHandler(ICrmLeadRepository leadRepository)
    : IRequestHandler<DeleteCrmLeadCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteCrmLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await leadRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (lead == null)
            return AppResponse.Fail("Không tìm thấy Lead.", statusCode: HttpStatusCode.NotFound);

        if (lead.Status == CrmLeadStatus.CONVERTED)
            return AppResponse.Fail("Không thể xóa Lead đã chuyển đổi thành Opportunity.", statusCode: HttpStatusCode.Conflict);

        leadRepository.Remove(lead);
        await leadRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success("Xóa Lead thành công.");
    }
}
