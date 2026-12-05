using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Handlers.Auth.Commands;

public class RegisterRequest : IRequest<AppResponse>
{
    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    public required string Username { get; set; }

    [Required]
    [MaxLength(CredentialValidationExtensions.MaxEmailLength)]
    [EmailAddress]
    public required string Email { get; set => field = value?.Trim()!; }

    [Required]
    [MinLength(CredentialValidationExtensions.MinPasswordLength)]
    [MaxLength(CredentialValidationExtensions.MaxPasswordLength)]
    public required string Password { get; set; }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? FirstName { get; set; }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? LastName { get; set; }
}

public class RegisterCommand(
    IUserRepository userRepository
) : IRequestHandler<RegisterRequest, AppResponse>
{
    public async Task<AppResponse> Handle(RegisterRequest request, CancellationToken cancellationToken)
    {
        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x =>
                x.DeletedAt == null &&
                ((x.UserName != null && x.UserName.ToLower() == normalizedUsername) ||
                 (x.Email != null && x.Email.ToLower() == normalizedEmail)),
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        if (dbUser != null)
        {
            if (string.Equals(request.Username, dbUser.UserName, StringComparison.OrdinalIgnoreCase))
                return AppResponse.Fail(MessageConstants.User.UserNameExists);

            if (string.Equals(request.Email, dbUser.Email, StringComparison.OrdinalIgnoreCase))
                return AppResponse.Fail(MessageConstants.User.EmailExists);

            return AppResponse.Fail(MessageConstants.User.Fail);
        }

        var newUser = new ApplicationUser
        {
            UserName = normalizedUsername,
            Email = normalizedEmail,
            NormalizedUserName = normalizedUsername.ToUpperInvariant(),
            NormalizedEmail = normalizedEmail.ToUpperInvariant(),
            FirstName = request.FirstName,
            LastName = request.LastName
        };

        var hasher = new PasswordHasher<ApplicationUser>();
        newUser.PasswordHash = hasher.HashPassword(newUser, request.Password);

        userRepository.Add(newUser);

        await userRepository.SaveChangesAsync(cancellationToken);

        // await mediator.Publish(new SendVerificationEmailRequest
        // {
        //     User = newUser
        // }, cancellationToken);

        return AppResponse.Success();
    }
}
