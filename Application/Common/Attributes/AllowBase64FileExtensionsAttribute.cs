using System.ComponentModel.DataAnnotations;
using Application.Common.Models;

namespace Application.Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class AllowBase64FileExtensionsAttribute(string allowExtensions) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null) return ValidationResult.Success;
        if (value is not List<Base64FileDefinition> files) return new ValidationResult("Invalid files!");

        var arrAllowExtensions = allowExtensions
            .Split(",")
            .Select(x => x.Trim())
            .ToList();

        return files.Any(file =>
        {
            var extension = Path.GetExtension(file.FileName).Replace(".", string.Empty);
            return !arrAllowExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
        })
            ? new ValidationResult($"Only extensions {string.Join(", ", allowExtensions)} are allowed!")
            : ValidationResult.Success;
    }
}