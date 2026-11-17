using System.ComponentModel.DataAnnotations;
using Application.Common.Models;

namespace Application.Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class MaxEachBase64FileSizeAttribute(long maxFileSize) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null) return ValidationResult.Success;
        var maxBase64Characters = (long)Math.Ceiling(maxFileSize * 1024 * 4.0 / 3.0);

        if (value is not List<Base64FileDefinition> files) return new ValidationResult("Invalid files!");

        return files.Any(file => file.Base64String.Length > maxBase64Characters)
            ? new ValidationResult(
                $"Maximum allowed each base64 file size is {maxBase64Characters} characters!")
            : ValidationResult.Success;
    }
}