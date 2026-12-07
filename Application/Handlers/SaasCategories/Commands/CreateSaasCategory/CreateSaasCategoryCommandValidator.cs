using Application.Handlers.SaasCategories.DTOs;
using FluentValidation;

namespace Application.Handlers.SaasCategories.Commands.CreateSaasCategory;

public class CreateSaasCategoryCommandValidator : AbstractValidator<CreateSaasCategoryCommand>
{
    public CreateSaasCategoryCommandValidator()
    {
        Include(new SaasCategoryWriteRequestValidator());
    }
}
