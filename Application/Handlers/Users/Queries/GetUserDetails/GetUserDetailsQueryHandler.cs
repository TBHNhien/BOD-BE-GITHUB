using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Mapster;
using MediatR;

namespace Application.Handlers.Users.Queries;

public class GetUserDetailsQueryHandler(
        IUserRepository userRepository,
        IRolePolicyRepository rolePolicyRepository,
        IRoleRepository roleRepository,
        IFileService fileService
    ) : IRequestHandler<GetUserDetailsQuery, AppResponse<UserDetailResponse>>
    {
        public async Task<AppResponse<UserDetailResponse>> Handle(GetUserDetailsQuery request, CancellationToken cancellationToken)
        {
            var user = await userRepository.FirstOrDefaultAsync(
                predicate: user => user.Id == request.Id,
                includes:
                [
                    nameof(ApplicationUser.Avatar),
                    $"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}.{nameof(ApplicationRole.RolePolicies)}.{nameof(RolePolicy.Policy)}",
                    $"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}",
                    $"{nameof(ApplicationUser.UserGroupMembers)}.{nameof(UserGroupMember.UserGroup)}",
                    $"{nameof(ApplicationUser.UserGroupMembers)}.{nameof(UserGroupMember.UserGroup)}.{nameof(UserGroup.GroupRoles)}.{nameof(UserGroupRole.Role)}",
                    $"{nameof(ApplicationUser.UserGroupMembers)}.{nameof(UserGroupMember.UserGroup)}.{nameof(UserGroup.GroupRoles)}.{nameof(UserGroupRole.Role)}.{nameof(ApplicationRole.RolePolicies)}.{nameof(RolePolicy.Policy)}",
                ],
                asNoTracking: true,
                cancellationToken: cancellationToken
            );

            if (user == null) return AppResponse<UserDetailResponse>.Fail();

            var dbUser = user.Adapt<UserDetailResponse>();
            
            if (dbUser.Avatar != null && user.Avatar != null)
            {
                dbUser.Avatar.FilePath = fileService.GetFileUrl(user.Avatar, false);
            }

            var userRoleIds = dbUser.UserRoles
                .Select(ur => ur.Id)
                .ToList();

            var roles = await roleRepository.GetAllAsync(
                predicate: r => userRoleIds.Contains(r.Id), 
                cancellationToken: cancellationToken
                );
            
            dbUser.UserRoles = roles.Select(r => new RoleResponse
            {
                Id = r.Id,
                Name = r.Name ?? string.Empty,
                NormalizedName = r.NormalizedName ?? string.Empty
            }).ToList();

            var allowedPolicyCodes = (await rolePolicyRepository.GetAllAsync(
                    predicate: p =>
                        userRoleIds.Contains(p.RoleId),
                    includes:
                    [
                        nameof(RolePolicy.Policy)
                    ],
                    asNoTracking: true,
                    cancellationToken: cancellationToken
                ))
                .Select(p => p.Policy!.Code)
                .ToList();
            dbUser.UserAllowedPolicyCodes = allowedPolicyCodes.Distinct().ToList();
            
            return AppResponse<UserDetailResponse>.Success(dbUser);
        }
    }
