using System.Text.Json;
using Application.Common.Constants;
using Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Middlewares;

public class GlobalExceptionHandler(RequestDelegate next, ILogger<GlobalExceptionHandler> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // SignalR hubs handle their own errors — do not intercept WebSocket connections
        if (context.Request.Path.StartsWithSegments("/hubs") ||
            context.Request.Path.StartsWithSegments("/notification-hub"))
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);

            if (context.Response.StatusCode >= 400 
                && !context.Response.HasStarted
                && context.Response.StatusCode != StatusCodes.Status401Unauthorized
                && context.Response.StatusCode != StatusCodes.Status403Forbidden)
            {
                var originalStatusCode = context.Response.StatusCode;

                context.Response.Clear();

                var problemDetails = new ProblemDetails
                {
                    Status = originalStatusCode,
                    Title = MessageConstants.Http.ErrorTitle(originalStatusCode),
                    Detail = MessageConstants.Http.RequestFailed
                };
                
                context.Response.StatusCode = originalStatusCode;
                context.Response.ContentType = "application/problem+json";

                var jsonResponse = JsonSerializer.Serialize(problemDetails, AppConstants.JsonSerializerOptions);

                await context.Response.WriteAsync(jsonResponse, context.RequestAborted);
            }
        }
        catch (Exception exception)
        {
            if (exception is BadHttpRequestException or ValidationException or AppException or ProjectDossierException)
            {
                logger.LogWarning(exception, "Request {Method} {Path} failed: {ErrorMessage}",
                    context.Request.Method, context.Request.Path, exception.Message);
            }
            else
            {
                logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                    context.Request.Method, context.Request.Path);
            }

            if (context.Response.HasStarted || context.RequestAborted.IsCancellationRequested)
            {
                logger.LogWarning("Skip writing error response: started/aborted.");
                throw;
            }

            if (exception is ValidationException validationException)
            {
                var errors = validationException.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.ErrorMessage).Distinct().ToArray());

                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                context.Response.ContentType = "application/problem+json";

                var firstErrorMessage = validationException.Errors
                    .Select(x => x.ErrorMessage)
                    .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));

                var problemDetail = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = MessageConstants.Validation.Failed,
                    Detail = firstErrorMessage,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Instance = context.Request.Path
                };

                var validationJson = JsonSerializer.Serialize(problemDetail, AppConstants.JsonSerializerOptions);
                await context.Response.WriteAsync(validationJson, context.RequestAborted);
                return;
            }

            var httpStatusCode = exception switch
            {
                ProjectDossierException dossierException => dossierException.StatusCode,
                BadHttpRequestException badHttpRequestException => badHttpRequestException.StatusCode,
                InvalidAccessTokenException => StatusCodes.Status401Unauthorized,
                InvalidPermissionsException => StatusCodes.Status403Forbidden,
                AppException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };

            context.Response.StatusCode = httpStatusCode;
            context.Response.ContentType = "application/problem+json";

            var problemDetails = new ProblemDetails
            {
                Status = httpStatusCode,
                Title = MessageConstants.Http.ErrorTitle(httpStatusCode),
                Detail = exception switch
                {
                    ProjectDossierException dossierException => dossierException.Message,
                    InvalidAccessTokenException => MessageConstants.Auth.InvalidToken,
                    InvalidPermissionsException => MessageConstants.Http.PermissionRequired,
                    InvalidRefreshTokenException => MessageConstants.Auth.InvalidRefreshToken,
                    AppException => exception.Message,
                    _ => MessageConstants.Http.RequestFailed
                },
                Instance = context.Request.Path
            };

            var jsonResponse = JsonSerializer.Serialize(problemDetails, AppConstants.JsonSerializerOptions);
            await context.Response.WriteAsync(jsonResponse, context.RequestAborted);
        }

    }
}
