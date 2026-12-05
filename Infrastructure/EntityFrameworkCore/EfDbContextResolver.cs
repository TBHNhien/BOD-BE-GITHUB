using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EntityFrameworkCore;

public interface IDbContextResolver
{
    DbContext Resolve<T>() where T : class;
}

public class EfDbContextResolver(IEnumerable<DbContext> contexts) : IDbContextResolver
{
    public DbContext Resolve<T>() where T : class
    {
        var entityType = typeof(T);
        var matches = contexts.Where(ctx =>
            ctx.Model.FindEntityType(entityType) is not null
        ).ToList();

        return matches.Count switch
        {
            0 => throw new InvalidOperationException($"No DbContext contains entity {entityType.Name}."),
            > 1 => throw new InvalidOperationException(
                $"Ambiguous DbContext for {entityType.Name}: {string.Join(", ", matches.Select(m => m.GetType().Name))}"
            ),
            _ => matches[0]
        };
    }
}