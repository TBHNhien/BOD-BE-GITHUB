using Application.Common.Models;
using Application.Handlers.Users.Queries;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Exceptions;
using MediatR;

namespace Application.Handlers.Auth;

public class GetCurrentUserInfoRequest : IRequest<AppResponse<UserDetailResponse>>;

public class GetCurrentUserInfoQuery(
    IMediator mediator,
    ICurrentUserService currentUserService,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService
) : IRequestHandler<GetCurrentUserInfoRequest, AppResponse<UserDetailResponse>>
{
    public async Task<AppResponse<UserDetailResponse>> Handle(
        GetCurrentUserInfoRequest request, CancellationToken cancellationToken
    )
    {
        if (currentUserService.UserId == null) return AppResponse<UserDetailResponse>.Fail();

        var userInfoResponse = await mediator.Send(new GetUserDetailsQuery
        {
            Id = currentUserService.UserId.Value
        }, cancellationToken);

        var userRoleIds = userInfoResponse.Data?.UserRoles.Select(r => r.Id).ToList() ?? [];

        var avatarId = userInfoResponse.Data?.Avatar?.Id;

        if (avatarId != null)
        {
            var fileAttachment = await fileAttachmentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == avatarId,
                asNoTracking: true,
                cancellationToken: cancellationToken
            );

            if (fileAttachment != null)
            {
                var filePath = fileService.GetFileUrl(fileAttachment, false);
                userInfoResponse.Data!.Avatar!.FilePath = filePath;
            }
        }

        // Check if current user roles (from jwt) is different from db user roles => throw InvalidAccessTokenException
        if (!new HashSet<ulong>(userRoleIds).SetEquals(currentUserService.RoleIds))
            throw new InvalidAccessTokenException();

        return userInfoResponse;
    }
}