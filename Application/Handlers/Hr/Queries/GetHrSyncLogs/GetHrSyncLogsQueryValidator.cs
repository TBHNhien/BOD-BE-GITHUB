using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Hr.Queries.GetHrSyncLogs;

public class GetHrSyncLogsQueryValidator : AbstractValidator<GetHrSyncLogsQuery>
{
    public GetHrSyncLogsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
