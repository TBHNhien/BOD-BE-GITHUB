using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.ResourceRoles.Commands.DeleteResourceRole;

public class DeleteResourceRoleCommandHandler(
    IResourceRoleRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteResourceRoleCommand, AppResponse>
{
    public Task<AppResponse> Handle(
        DeleteResourceRoleCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var role = await repository.GetForUpdateAsync(request.Id, ct);
            if (role == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            if (await repository.HasAssignedActiveProjectsAsync(role.Id, ct))
                return AppResponse.Fail(
                    "Không thể xóa vai trò đang được gán cho dự án. Hãy chuyển trạng thái sang ngừng hoạt động hoặc gỡ vai trò khỏi dự án trước.",
                    statusCode: HttpStatusCode.Conflict);

            repository.Remove(role);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
