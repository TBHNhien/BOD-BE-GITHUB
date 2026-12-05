namespace Domain.Exceptions;

public sealed class ProjectDossierException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
