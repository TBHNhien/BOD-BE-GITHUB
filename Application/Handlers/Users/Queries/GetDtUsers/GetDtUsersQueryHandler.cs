using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.Users.Queries
{
    public class GetDtUsersQueryHandler(
    IUserRepository userRepository,
    ICurrentUserService currentUserService
) : IRequestHandler<GetDtUsersQuery, AppResponse<DatatablesResponse<UserInfo>>>
    {
        public async Task<AppResponse<DatatablesResponse<UserInfo>>> Handle(
            GetDtUsersQuery request, CancellationToken cancellationToken
        )
        {
            var pageSize = request.Length > 0 ? request.Length : AppConstants.MaxPageSize;
            var pageNumber = request.Start / pageSize;

            var filtered = request.Search.TryGetValue("value", out var rawKeywords) &&
                           !string.IsNullOrWhiteSpace(rawKeywords);
            var searchPredicate = SearchNormalizer.BuildTextSearchPredicate<ApplicationUser>(
                filtered ? rawKeywords : null,
                x => x.UserName,
                x => x.Email,
                x => x.FirstName,
                x => x.LastName);

            var orderStatement = string.Empty;
            var dictFields = new List<string>
            {
                nameof(ApplicationUser.UserName),
                nameof(ApplicationUser.FullName),
                nameof(ApplicationUser.Email),
                nameof(ApplicationUser.PhoneNumber),
                nameof(ApplicationUser.Gender),
                nameof(ApplicationUser.Birthday)
            }
                .Select((str, idx) => new { Key = (idx + 1).ToString(), Value = str })
                .ToDictionary(x => x.Key, x => x.Value);
            if (request.Order != null)
            {
                var requestOrders = new List<string>();
                foreach (var kvOrder in request.Order)
                {
                    var columnIndex = kvOrder.Value["column"];
                    if (!dictFields.TryGetValue(columnIndex, out var field)) continue;

                    requestOrders.Add($"{field} {kvOrder.Value["dir"]}");
                }

                orderStatement = string.Join(", ", requestOrders);
            }

            orderStatement = string.IsNullOrWhiteSpace(orderStatement)
                ? $"{nameof(ApplicationUser.LastModifiedAt)} desc"
                : $"{nameof(ApplicationUser.LastModifiedAt)} desc, {orderStatement}";

            var (items, totalRecords) = await userRepository
                .GetDtPaginationAsync(
                    searchPredicate.AndAlso(x =>
                        x.UserRoles.All(y =>
                            (
                                // SuperAdministrator can get all users
                                y.Role.Name == nameof(AppRoleEnum.SuperAdministrator) &&
                                currentUserService.RoleIds.Contains(y.Role.Id)
                            ) ||
                            // If not SuperAdministrator, exclude all SuperAdministrator users
                            y.Role.Name != nameof(AppRoleEnum.SuperAdministrator)
                        ) &&
                        (request.ExcludedUserIds.Count == 0 || !request.ExcludedUserIds.Contains(x.Id)) &&
                        (!request.IgnoreDisabled || (request.IgnoreDisabled && x.Status == UserStatusEnum.Verified))),
                    [
                        nameof(ApplicationUser.Avatar),
                    nameof(ApplicationUser.UserRoles)
                    ],
                    orderStatement,
                    pageNumber,
                    pageSize,
                    cancellationToken
                );

            var response = new DatatablesResponse<UserInfo>
            {
                Draw = request.Draw,
                RecordsTotal = totalRecords,
                RecordsFiltered = filtered ? items.Count : totalRecords,
                Data = items.Select(x => x.Adapt<UserInfo>()).ToList()
            };

            return AppResponse<DatatablesResponse<UserInfo>>.Success(response);
        }
    }
}
