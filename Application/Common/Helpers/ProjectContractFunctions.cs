namespace Application.Common.Helpers;

// Translated to PostgreSQL functions before filtering, ordering and pagination.
public static class ProjectContractFunctions
{
    public static decimal? CurrentValue(ulong projectId) => throw new NotSupportedException("Database query only.");
    public static decimal? CurrentTax(ulong projectId) => throw new NotSupportedException("Database query only.");
}
