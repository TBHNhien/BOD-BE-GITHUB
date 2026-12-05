using Application.Common.Models;
using Application.Handlers.Auth.Commands;
using Application.Handlers.Auth;
using Application.Handlers.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AuthEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/auth")
            .WithTags("Auth");

        group.MapPost("/login", LoginAsync)
            .RequireRateLimiting("AuthRateLimit")
            .WithName("Login")
            .WithSummary("Authenticate user")
            .WithDescription("Authenticate with email and password and return token information.")
            .Accepts<LoginRequest>("application/json")
            .Produces<AppResponse<LoginResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/refresh-token", RefreshTokenAsync)
            .WithName("RefreshToken")
            .WithSummary("Refresh access token")
            .WithDescription("Refresh access token using a valid refresh token.")
            .Accepts<RefreshTokenRequest>("application/json")
            .Produces<AppResponse<JwtResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/logout", LogoutAsync)
            .RequireAuthorization()
            .WithName("Logout")
            .WithSummary("Logout current user")
            .WithDescription("Revoke the current refresh token and logout the authenticated user.")
            .Accepts<LogoutRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/resend-verification-email", ResendVerificationEmailAsync)
            .WithName("ResendVerificationEmail")
            .WithSummary("Resend verification email")
            .WithDescription("Resend verification email for an unverified account.")
            .Accepts<ResendVerificationEmailRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/forgot-password", ForgotPasswordAsync)
            .WithName("ForgotPassword")
            .WithSummary("Request password reset")
            .WithDescription("Generate and send a reset password OTP to the given email.")
            .Accepts<ForgotPasswordRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/reset-password", ResetPasswordAsync)
            .WithName("ResetPassword")
            .WithSummary("Reset password")
            .WithDescription("Reset password using a valid reset token and new password.")
            .Accepts<ResetPasswordRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/verify-email", VerifyEmailAsync)
            .WithName("VerifyEmail")
            .WithSummary("Verify email")
            .WithDescription("Verify account email using a verification token.")
            .Accepts<VerifyEmailRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/verify-reset-otp", VerifyResetOtpAsync)
            .WithName("VerifyResetOtp")
            .WithSummary("Verify reset OTP")
            .WithDescription("Validate OTP and return a reset token.")
            .Accepts<VerifyResetOtpRequest>("application/json")
            .Produces<AppResponse<VerifyResetOtpResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/register", RegisterAsync)
            .WithName("Register")
            .WithSummary("Register user")
            .WithDescription("Create a new user account.")
            .Accepts<RegisterRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/me", GetCurrentUserInfoAsync)
            .RequireAuthorization(new AuthorizeAttribute
            {
                AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme
            })
            .WithName("GetCurrentUserInfo")
            .WithSummary("Get current user profile")
            .WithDescription("Return the currently authenticated user profile.")
            .Produces<AppResponse<UserDetailResponse>>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> RegisterAsync([FromBody] RegisterRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> LoginAsync([FromBody] LoginRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> RefreshTokenAsync([FromBody] RefreshTokenRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> LogoutAsync([FromBody] LogoutRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> ResendVerificationEmailAsync([FromBody] ResendVerificationEmailRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> ForgotPasswordAsync([FromBody] ForgotPasswordRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> ResetPasswordAsync([FromBody] ResetPasswordRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> VerifyEmailAsync([FromBody] VerifyEmailRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> VerifyResetOtpAsync([FromBody] VerifyResetOtpRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetCurrentUserInfoAsync(IMediator mediator)
    {
        var response = await mediator.Send(new GetCurrentUserInfoRequest());
        return response.ToResult();
    }
}
