using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.Users.Queries
{
    public class GetDtUserGroupsQueryHandler(
    IUserGroupRepository userGroupRepository
) : IRequestHandler<GetDtUserGroupsQuery, AppResponse<DatatablesResponse<UserGroup>>>
    {
        public async Task<AppResponse<DatatablesResponse<UserGroup>>> Handle(
            GetDtUserGroupsQuery request, CancellationToken cancellationToken
        )
        {
            var pageSize = request.Length > 0 ? request.Length : AppConstants.MaxPageSize;
            var pageNumber = request.Start / pageSize;

            var filtered = request.Search.TryGetValue("value", out var rawKeywords) &&
                           !string.IsNullOrWhiteSpace(rawKeywords);
            var searchPredicate = SearchNormalizer.BuildTextSearchPredicate<UserGroup>(
                filtered ? rawKeywords : null,
                x => x.Name,
                x => x.Description);

            var orderStatement = string.Empty;
            var dictFields = new List<string>
            {
                nameof(UserGroup.Name),
                nameof(UserGroup.Description)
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
                ? $"{nameof(UserGroup.LastModifiedAt)} desc"
                : $"{nameof(UserGroup.LastModifiedAt)} desc, {orderStatement}";

            var (items, totalRecords) = await userGroupRepository
                .GetDtPaginationAsync(
                    searchPredicate.AndAlso(x =>
                        (request.ExcludedUserGroupIds.Count == 0 || !request.ExcludedUserGroupIds.Contains(x.Id)) &&
                        (!request.IgnoreDisabled || (request.IgnoreDisabled && x.IsActive))),
                    [
                        nameof(UserGroup.Members),
                    $"{nameof(UserGroup.Members)}.{nameof(UserGroupMember.User)}",
                    nameof(UserGroup.GroupRoles),
                    $"{nameof(UserGroup.GroupRoles)}.{nameof(UserGroupRole.Role)}"
                    ],
                    orderStatement,
                    pageNumber,
                    pageSize,
                    cancellationToken
                );

            var response = new DatatablesResponse<UserGroup>
            {
                Draw = request.Draw,
                RecordsTotal = totalRecords,
                RecordsFiltered = filtered ? items.Count : totalRecords,
                Data = items
            };

            return AppResponse<DatatablesResponse<UserGroup>>.Success(response);
        }
    }
}
