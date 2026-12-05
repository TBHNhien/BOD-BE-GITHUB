using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;

namespace Application.Common.Models;

public class DatatablesRequest
{
    [Required] [Range(0, int.MaxValue)] public required int Start { get; set; }

    [Required]
    [Range(0, AppConstants.MaxPageSize)]
    public required int Length { get; set; }

    [Required] public required int Draw { get; set; } = 1;
    [Required] public required Dictionary<string, string> Search { get; set; }
    public Dictionary<int, Dictionary<string, string>>? Order { get; set; }
}

public class DatatablesResponse<T>
{
    public int Draw { get; set; }
    public int RecordsTotal { get; set; }
    public int RecordsFiltered { get; set; }
    public required List<T> Data { get; set; }
}