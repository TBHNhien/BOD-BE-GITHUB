using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Interfaces.Paginate;

public interface IPaginate<TResult>
{
    int Size { get; }
    int Page { get; }
    int Total { get; }
    int TotalPages { get; }
    IList<TResult> Items { get; }
}
