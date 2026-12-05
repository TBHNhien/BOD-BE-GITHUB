using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class PolicyRepository : BaseRepository<Policy>, IPolicyRepository
{
    private readonly IDbContextResolver _resolver;

    public PolicyRepository(IDbContextResolver resolver) : base(resolver)
    {
        _resolver = resolver;
    }

    public async Task<List<string>> GetAllPoliciesByUserId(ulong userId)
    {
        var context = _resolver.Resolve<Policy>();

        return await context.Set<ApplicationUser>()
            .Where(u => u.Id == userId)
            .SelectMany(u => u.UserRoles)
            .SelectMany(ur => ur.Role.RolePolicies)
            .Where(rp => rp.Policy != null)
            .Select(rp => rp.Policy!.Code)
            .Distinct()
            .ToListAsync();
    }
}