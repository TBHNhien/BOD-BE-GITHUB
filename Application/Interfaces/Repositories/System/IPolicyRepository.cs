using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IPolicyRepository : IBaseRepository<Policy>
{
    Task<List<string>> GetAllPoliciesByUserId(ulong userId);
}