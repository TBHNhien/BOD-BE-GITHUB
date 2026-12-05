using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using System.Text.Json;

namespace WebApi.Middlewares;

public class AccessTokenBlacklistMiddleware
{
    private readonly RequestDelegate _next;

    public AccessTokenBlacklistMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context, IAccessTokenBlacklistService blacklistService, IAuthorizationPolicyProvider policyProvider)
    {
        if (context.User.Identity?.IsAuthenticated == true && await RequiresAuthorization(context, policyProvider))
        {
            var authHeader = context.Request.Headers["Authorization"].ToString();

            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
            {
                var token = authHeader.Replace("Bearer ", "");

                var isBlacklisted = await blacklistService.ExistsAsync(token);

                if (isBlacklisted)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";

                    var response = new AppResponse
                    {
                        Result = false,
                        StatusCode = 401,
                        Message = MessageConstants.Http.Unauthorized,
                        Exception = null,
                        TraceId = context.TraceIdentifier
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(response));
                    return;
                }
            }
        }

        await _next(context);
    }

    private static async Task<bool> RequiresAuthorization(HttpContext context, IAuthorizationPolicyProvider policyProvider)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint == null) return false;

        // Nếu endpoint có [AllowAnonymous] thì bỏ qua
        var allowAnonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>();
        if (allowAnonymous != null) return false;

        // Nếu endpoint có [Authorize] thì cần check
        var authorizeMetadata = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        if (authorizeMetadata.Count > 0) return true;

        // Kiểm tra fallback authorization policy (nếu có cấu hình RequireAuthenticatedUser globally)
        var fallbackPolicy = await policyProvider.GetFallbackPolicyAsync();
        if (fallbackPolicy != null)
        {
            return fallbackPolicy.Requirements.Any(r => r is DenyAnonymousAuthorizationRequirement);
        }

        return false;
    }
}