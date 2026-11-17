using System.ComponentModel.DataAnnotations;
using Application.Common.Models;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Auth.Commands;

public class LogoutRequest : IRequest<AppResponse>
{
    [Required]
    public string? RefreshToken { get; set; }
}

public class LogoutCommand(
    IAuthService authService
) : IRequestHandler<LogoutRequest, AppResponse>
{
    public async Task<AppResponse> Handle(LogoutRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LogoutAsync(request.RefreshToken!, cancellationToken);

        if (result.IsT1) return AppResponse.Fail(result.AsT1.Description);

        return AppResponse.Success();
    }
}
