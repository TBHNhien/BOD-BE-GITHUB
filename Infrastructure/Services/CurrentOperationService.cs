using Application.Interfaces.Services;

namespace Infrastructure.Services;
public class CurrentOperationService : ICurrentOperationService
{
    public Guid? ChangeSetId { get; set; }
}