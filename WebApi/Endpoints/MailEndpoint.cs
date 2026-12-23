using Application.Common.Configs;
using Application.Common.Models;
using Domain.Enums;
using Microsoft.Extensions.Options;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class MailEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/admin/mail")
            .WithTags("Mail")
            .RequireAuthorization(policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => context.User.FindAll("role_id").Any(claim =>
                    ulong.TryParse(claim.Value, out var roleId)
                    && roleId == (ulong)AppRoleEnum.SuperAdministrator)));

        group.MapGet("/config", GetMailConfig)
            .WithName("GetMailConfig")
            .WithSummary("Get effective Postmark configuration")
            .WithDescription("Return the Postmark configuration used by the email service, including the plaintext server token. Only SuperAdministrator accounts can access this endpoint.")
            .Produces<AppResponse<MailConfig>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return endpoint;
    }

    private static IResult GetMailConfig(HttpContext context, IOptions<MailConfig> mailConfig)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.Pragma = "no-cache";

        return AppResponse<MailConfig>.Success(mailConfig.Value).ToResult();
    }
}
