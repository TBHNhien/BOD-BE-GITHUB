using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using System.Text.Json;
using Application.Interfaces.Repositories.System;
using OpenIddict.Abstractions;

namespace Infrastructure.Security.Authorization;

public class PermissionAuthorizationHandler(
    IDistributedCache cache,
    IServiceScopeFactory scopeFactory
) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // 1. Kiểm tra SuperAdmin qua claim role_id
        var roleIds = context.User
            .FindAll("role_id")
            .Select(x => ulong.TryParse(x.Value, out var id) ? id : 0)
            .Where(x => x > 0)
            .ToHashSet();

        if (roleIds.Contains((ulong)AppRoleEnum.SuperAdministrator))
        {
            context.Succeed(requirement);
            return;
        }

        // 2. Lấy UserId (từ claim 'sub')
        var userIdStr = context.User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value
                        ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? context.User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdStr) || !ulong.TryParse(userIdStr, out var userId))
        {
            context.Fail();
            return;
        }

        // 3. Lấy danh sách Policies từ Cache
        var cacheKey = UserPolicyCache.KeyFor(userId);
        List<string>? policies = null;

        var cachedData = await cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            policies = JsonSerializer.Deserialize<List<string>>(cachedData);
        }

        // Nếu Cache Miss -> Truy vấn DB qua IPolicyRepository và lưu lại Cache
        if (policies == null)
        {
            using var scope = scopeFactory.CreateScope();
            var policyRepository = scope.ServiceProvider.GetRequiredService<IPolicyRepository>();

            policies = (await policyRepository.GetAllPoliciesByUserId(userId)).ToList();

            await cache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(policies),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
                }
            );
        }

        // 4. So khớp quyền (hỗ trợ nhiều quyền cách nhau bởi '|' theo logic HOẶC)
        var requiredPermissions = requirement.Permission.Split(
            '|',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (requiredPermissions.Any(p => policies.Contains(p)))
        {
            context.Succeed(requirement);
            return;
        }

        context.Fail();
    }
}