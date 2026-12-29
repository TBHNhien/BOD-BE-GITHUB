using Application.Common.Constants;
using Application.Common.Localization;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.ResourceRoles.DTOs;

public class ResourceRoleWriteRequest
{
    public string? Code { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant(); }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public decimal DefaultUnitCost { get; set; }
    public string Currency { get; set => field = string.IsNullOrWhiteSpace(value) ? "VND" : value.Trim().ToUpperInvariant(); } = "VND";
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    internal void ApplyTo(ResourceRole role)
    {
        role.Name = Name;
        role.DefaultUnitCost = DefaultUnitCost;
        role.Currency = Currency;
        role.Description = Description;
        role.SortOrder = SortOrder;
        role.IsActive = IsActive;
    }
}

internal class ResourceRoleWriteRequestValidator : AbstractValidator<ResourceRoleWriteRequest>
{
    public ResourceRoleWriteRequestValidator()
    {
        RuleFor(x => x.Code)
            .MaximumLength(50)
            .Matches("^[A-Z0-9_\\-]+$")
            .WithMessage(_ => L.Get("ResourceRole_InvalidCodePattern"))
            .When(x => x.Code != null);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .Must(x => !x.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));

        RuleFor(x => x.DefaultUnitCost)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 2, true);

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Matches("^[A-Z]{3}$");

        RuleFor(x => x.Description)
            .MaximumLength(500)
            .Must(x => x == null || !x.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Description"));

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0);
    }
}
