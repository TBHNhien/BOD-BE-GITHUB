namespace Application.Handlers.Addresses.Queries;

public class OpenApiResponse<T> where T : class
{
    public bool Success { get; set; }
    public T Data { get; set; } = default!;
}
