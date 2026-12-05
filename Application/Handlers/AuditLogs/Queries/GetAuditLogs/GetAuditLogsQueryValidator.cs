using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogs;

public class GetAuditLogsQueryValidator : AbstractValidator<GetAuditLogsQuery>
{
    public GetAuditLogsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage(_ => MessageConstants.Validation.PageOutOfRange);

        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(500);
        RuleFor(x => x.EntityId).MaximumLength(128);
        RuleFor(x => x.FieldName).MaximumLength(128);
        RuleFor(x => x.IpAddress).MaximumLength(AuditLogConstants.MaxIpAddressLength);

        RuleFor(x => x.CreatorId)
            .InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.CreatorId.HasValue);

        RuleFor(x => x.Category)
            .Must(category => AuditLogConstants.Categories.Valid.Contains(category!, StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrEmpty(x.Category))
            .WithMessage($"Category must be one of: {string.Join(", ", AuditLogConstants.Categories.Valid)}.");

        RuleFor(x => x.Actions)
            .Must((request, _) =>
            {
                var actions = request.GetNormalizedActions();
                return actions.Length <= 20 &&
                       actions.All(a => AuditLogConstants.Actions.All.Contains(a, StringComparer.OrdinalIgnoreCase));
            })
            .When(x => x.Actions is { Length: > 0 })
            .WithMessage($"Actions must be in: {string.Join(", ", AuditLogConstants.Actions.All)}.");

        RuleFor(x => x.EntityTables)
            .Must((request, _) =>
            {
                var tables = request.GetNormalizedEntityTables();
                return tables.Length <= 50 && tables.All(t => t.Length <= 128);
            })
            .When(x => x.EntityTables is { Length: > 0 })
            .WithMessage("EntityTables can contain at most 50 entries, each up to 128 characters.");

        RuleFor(x => x.ToDate)
            .GreaterThanOrEqualTo(x => x.FromDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("ToDate must be greater than or equal to FromDate.");

        RuleFor(x => x.SortDirection)
            .Must(dir => string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrEmpty(x.SortDirection))
            .WithMessage(_ => MessageConstants.Validation.InvalidSortDirection);
    }
}
