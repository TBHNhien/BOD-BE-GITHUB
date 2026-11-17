using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;

namespace Application.Common.Models;

public class PaginationRequest
{
    [System.ComponentModel.DefaultValue(1)]
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    
    [System.ComponentModel.DefaultValue(20)]
    [Range(1, AppConstants.MaxPageSize)]
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}

public class PaginationResponse<T> where T : class
{
    public int Size { get; set; }
    public int Page { get; set; }
    public int Total { get; set; }
    public int TotalPages { get; set; }
    public List<T> Items { get; set; } = [];
    
}