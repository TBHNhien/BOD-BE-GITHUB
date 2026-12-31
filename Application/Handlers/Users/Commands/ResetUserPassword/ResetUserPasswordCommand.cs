using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Users.Commands.ResetUserPassword;

/// <summary>Đặt lại mật khẩu của người dùng về <c>AppConstants.DefaultPassword</c>; <c>Data</c> trả về mật khẩu đó.</summary>
public sealed record ResetUserPasswordCommand(ulong Id) : IRequest<AppResponse<string>>;
