using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class MaxEachFileSizeAttribute(long maxFileSize) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFileCollection files) return new ValidationResult("Invalid files!");

        return files.Any(file => file.Length > maxFileSize * 1024)
            ? new ValidationResult($"Maximum allowed each file size is {maxFileSize}KB!")
            : ValidationResult.Success;
    }
}