using Application.Common.Models;
using Application.Common.Constants;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace WebApi.Extensions
{
    public static class EndpointResultExtensions
    {
        public static IResult ToResult(this AppResponse result, HttpContext? context = null)
        {
            if (result.Result)
            {
                var statusCode = result.StatusCode == 0 ? (int)HttpStatusCode.OK : result.StatusCode;
                return Results.StatusCode(statusCode);
            }
            var errorStatusCode = result.StatusCode == 0 ? StatusCodes.Status400BadRequest : result.StatusCode;
            return Results.Problem(
                title: MessageConstants.Http.ErrorTitle(errorStatusCode),
                detail: result.Message,
                statusCode: errorStatusCode,
                instance: context?.Request.Path);
        }

        public static IResult ToResult<T>(this AppResponse<T> result, HttpContext? context = null)
        {
            var statusCode = result.StatusCode == 0
                ? result.Result ? (int)HttpStatusCode.OK : StatusCodes.Status400BadRequest
                : result.StatusCode;
            if (result.Result || statusCode == StatusCodes.Status422UnprocessableEntity && result.Data != null)
            {
                return Results.Json(result, statusCode: statusCode);
            }
            return Results.Problem(
                title: MessageConstants.Http.ErrorTitle(statusCode),
                detail: result.Message,
                statusCode: statusCode,
                instance: context?.Request.Path);
        }

        public static Dictionary<string, string[]> ValidateObject<T>(this T model)
        {
            var validationContext = new ValidationContext(model!);
            var validationResult = new List<ValidationResult>();

            Validator.TryValidateObject(model!, validationContext, validationResult, true);

            return validationResult
                .SelectMany(x => x.MemberNames.DefaultIfEmpty(string.Empty)
                .Select(member => new { member, x.ErrorMessage }))
                .GroupBy(x => x.member)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage ?? MessageConstants.Common.InvalidValue).ToArray());
        }
    }
}
