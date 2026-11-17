using Application.Common.Helpers;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class VietnamWardRepository(IDbContextResolver dbContextResolver) 
    : BaseRepository<VietnamWard>(dbContextResolver), IVietnamWardRepository
{
    public async Task<int> RebuildNameSearchNormalizedAsync(CancellationToken cancellationToken = default)
    {
        const int batchSize = 500;
        var updated = 0;

        while (true)
        {
            var batch = await GetDbContext().VietnamWards
                .Where(x => string.IsNullOrWhiteSpace(x.NameSearchNormalized))
                .OrderBy(x => x.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
                break;

            foreach (var ward in batch)
            {
                ward.NameSearchNormalized = SearchNormalizer.Normalize(ward.Name);
            }

            await GetDbContext().SaveChangesAsync(cancellationToken);
            updated += batch.Count;
        }

        return updated;
    }
}
