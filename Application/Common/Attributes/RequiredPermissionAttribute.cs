namespace Application.Common.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequiredPermissionAttribute(bool isRequired = true) : Attribute
{
    public bool IsRequired { get; } = isRequired;
}