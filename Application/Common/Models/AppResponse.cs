using System.Diagnostics;
using System.Net;
using Application.Common.Constants;

namespace Application.Common.Models;

public class AppResponse
{
    public bool Result { get; set; }

    public int StatusCode { get; set; }
    public string? Message { get; set; }
    public string? Exception { get; set; }
    public string? TraceId { get; set; } = Activity.Current?.TraceId.ToString();

    public static AppResponse Success(
        string? message = null,
        HttpStatusCode statusCode = HttpStatusCode.OK
    )
    {
        return new AppResponse
        {
            Result = true,
            Message = message ?? MessageConstants.MessageResponse.Success,
            StatusCode = (int)statusCode
        };
    }

    public static AppResponse Fail(
        string? message = null,
        Exception? exception = null,
        HttpStatusCode statusCode = HttpStatusCode.BadRequest
    )
    {
        return new AppResponse
        {
            Result = false,
            Exception = exception?.StackTrace ?? null,
            Message = message ?? MessageConstants.Http.ErrorTitle((int)statusCode),
            StatusCode = (int)statusCode
        };
    }
}

public class AppResponse<T> : AppResponse
{
    public T? Data { get; set; }

    public static AppResponse<T> Success(
        T? data = default,
        string? message = null,
        HttpStatusCode statusCode = HttpStatusCode.OK
    )
    {
        return new AppResponse<T>
        {
            Data = data,
            Result = true,
            Message = message ?? MessageConstants.MessageResponse.Success,
            StatusCode = (int)statusCode
        };
    }

    public static AppResponse<T> Fail(
        string? message = null,
        Exception? exception = null,
        T? data = default,
        HttpStatusCode statusCode = HttpStatusCode.BadRequest
    )
    {
        return new AppResponse<T>
        {
            Data = data,
            Result = false,
            Exception = exception?.StackTrace ?? null,
            Message = message ?? MessageConstants.Http.ErrorTitle((int)statusCode),
            StatusCode = (int)statusCode
        };
    }
}