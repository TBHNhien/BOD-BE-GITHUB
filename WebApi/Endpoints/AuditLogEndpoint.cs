using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AuditLogs.Commands.RemoveAuditLogBeforeDate;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AuditLogEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapDelete("/audits", RemoveAuditLogsAsync)
            .RequireAuthorization()
            .RequireAuthorization(Permissions.AuditLog.Delete)
            .WithTags("AuditLogs")
            .WithName("RemoveAuditLogs")
            .WithSummary("Remove audit logs")
            .WithDescription("Remove audit logs created before the given cutoff date.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> RemoveAuditLogsAsync([AsParameters] RemoveAuditLogBeforeDateCommand request, IMediator mediator)
    {
        var result = await mediator.Send(request);

        return AppResponse.Success(MessageConstants.AuditLog.DeletedLogs(result.DeletedCount)).ToResult();
    }
}
