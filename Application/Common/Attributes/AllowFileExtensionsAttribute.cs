using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class AllowFileExtensionsAttribute(string allowExtensions) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFileCollection files) return new ValidationResult("Invalid files!");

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