using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Users.Queries;

public class GetUsersQueryHandler(
IUserRepository userRepository,
ICurrentUserService currentUserService,
IFileService fileService
) : IRequestHandler<GetUsersQuery, AppResponse<IPaginate<UserReponse>>>
{
    public async Task<AppResponse<IPaginate<UserReponse>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var searchPredicate = SearchNormalizer.BuildTextSearchPredicate<ApplicationUser>(
            request.SearchTerm,
            x => x.UserName,
            x => x.Email,
            x => x.LastName + " " + x.FirstName,
            x => x.PhoneNumber);

        var userEntities = await userRepository.GetPagingListAsync(
            predicate: searchPredicate.AndAlso(x =>
                x.UserRoles.All(y =>
                    (
                        y.Role.Name == nameof(AppRoleEnum.SuperAdministrator) &&
                        currentUserService.RoleIds.Contains(y.Role.Id)
                    ) ||
                    y.Role.Name != nameof(AppRoleEnum.SuperAdministrator)
                ) &&
                (!request.RoleId.HasValue || x.UserRoles.Any(ur => ur.RoleId == request.RoleId.Value)) &&
                (!request.Status.HasValue || x.Status == (request.Status.Value ? UserStatusEnum.Verified : UserStatusEnum.Disabled))),
            includes:
            [
                nameof(ApplicationUser.Avatar),
                $"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"
            ],
            orderBy: q => q.OrderByDescending(x => x.CreatedAt),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken
        );

        var userResponses = userEntities.Items.Adapt<List<UserReponse>>();

        for (int i = 0; i < userResponses.Count; i++)
        {
            if (userResponses[i].Avatar != null && userEntities.Items[i].Avatar != null)
            {
                userResponses[i].Avatar!.FilePath = fileService.GetFileUrl(userEntities.Items[i].Avatar!, false);
            }
        }

        var result = userEntities.WithItems(userResponses);

        return AppResponse<IPaginate<UserReponse>>.Success(result);
    }
}
