using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IUserRepository : IBaseRepository<ApplicationUser>
{
    Task<bool> ExistsIncludingDeletedAsync(string userName, string email, CancellationToken cancellationToken);
}
