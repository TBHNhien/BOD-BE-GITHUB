using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Products.Commands.ImportProductDocumentsFromCompany;

public class ImportProductDocumentsFromCompanyCommandValidator : AbstractValidator<ImportProductDocumentsFromCompanyCommand>
{
    private const int MaxBatchSize = 50;

    public ImportProductDocumentsFromCompanyCommandValidator()
    {
        RuleFor(x => x.ProductId)
            .InclusiveBetween(1UL, (ulong)long.MaxValue);

        RuleFor(x => x.Type)
            .IsInEnum();

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Vui lòng chọn ít nhất một tài liệu từ Kho Tài Liệu Công Ty.")
            .Must(items => items is { Count: <= MaxBatchSize })
            .WithMessage($"Chỉ được chọn tối đa {MaxBatchSize} tài liệu mỗi lần.")
            .Must(items => items == null || items.Select(i => i.CompanyDocumentId).Distinct().Count() == items.Count)
            .WithMessage("Danh sách tài liệu chọn có ID bị trùng lặp.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.CompanyDocumentId)
                .InclusiveBetween(1UL, (ulong)long.MaxValue);

            item.RuleFor(i => i.DisplayName)
                .MaximumLength(255)
                .Must(v => v == null || !v.Contains('\0'))
                .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("DisplayName"));

            item.RuleFor(i => i.Notes)
                .MaximumLength(2000)
                .Must(v => v == null || !v.Contains('\0'))
                .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
        });
    }
}
