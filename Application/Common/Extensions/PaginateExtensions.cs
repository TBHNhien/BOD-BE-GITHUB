using Application.Interfaces.Paginate;

namespace Application.Common.Extensions;

public static class PaginateExtensions
{
    public static IPaginate<TDest> WithItems<TSource, TDest>(
        this IPaginate<TSource> source,
        IList<TDest> items) => new PaginateResult<TDest>
        {
            Page = source.Page,
            Size = source.Size,
            Total = source.Total,
            TotalPages = source.TotalPages,
            Items = items
        };
    private sealed class PaginateResult<T> : IPaginate<T>
    {
        public int Size { get; init; }
        public int Page { get; init; }
        public int Total { get; init; }
        public int TotalPages { get; init; }
        public IList<T> Items { get; init; } = new List<T>();
    }
}