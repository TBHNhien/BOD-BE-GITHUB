namespace Application.Interfaces.Services;

public interface ICurrentOperationService
{
    Guid? ChangeSetId { get; set; }
}
