using FluentValidation;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogDetails;

public class GetAuditLogDetailsQueryValidator : AbstractValidator<GetAuditLogDetailsQuery>
{
    public GetAuditLogDetailsQueryValidator()
    {
        RuleFor(x => x.ChangeSetId).NotEmpty();
    }
}
