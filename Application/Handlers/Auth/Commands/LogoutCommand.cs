using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Auth.Commands;

public class LogoutRequest : IRequest<AppResponse>
{
    [Required]
    public string? RefreshToken { get; set; }
}

public class LogoutCommand(
    IAuthService authService,
    IAuditLogRepository auditLogRepository,
    ICurrentUserService currentUserService
) : IRequestHandler<LogoutRequest, AppResponse>
{
    public async Task<AppResponse> Handle(LogoutRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LogoutAsync(request.RefreshToken!, cancellationToken);

        if (result.IsT1) return AppResponse.Fail(result.AsT1.Description);

        auditLogRepository.Add(new AuditLog
        {
            Action = AuditLogConstants.Actions.Logout,
            EntityTable = AuditLogConstants.AuthEntityTable,
            EntityId = currentUserService.UserId?.ToString() ?? string.Empty,
            FieldName = AuditLogConstants.Fields.Email,
            NewValue = string.IsNullOrWhiteSpace(currentUserService.Email)
                ? currentUserService.UserName
                : currentUserService.Email,
            CreatorId = currentUserService.UserId
        });
        await auditLogRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success();
    }
}
