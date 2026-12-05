using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Infrastructure.Services;

/// <summary>
/// Seeds OpenIddict clients and scopes into the database.
/// Must be called AFTER EF Core migrations have been applied to avoid
/// "relation does not exist" errors on first startup.
/// </summary>
public static class OpenIddictSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await SeedCcClientAsync(manager, configuration, ct);
        await SeedScopesAsync(scope.ServiceProvider, ct);
    }

    // ── CC (Call Center) Client ──────────────────────────────────────────────
    private static async Task SeedCcClientAsync(
        IOpenIddictApplicationManager manager,
        IConfiguration configuration,
        CancellationToken ct)
    {
        var clientId = configuration["OpenIddictConfig:Clients:CoreClient:ClientId"]
                       ?? throw new InvalidOperationException("CoreClient ClientId is not configured");

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            ClientSecret = configuration["OpenIddictConfig:Clients:CoreClient:ClientSecret"],
            DisplayName = "Core API App",

            ClientType = ClientTypes.Confidential,

            ConsentType = ConsentTypes.Explicit,

            Permissions =
            {
                // ========================
                // 🔹 ENDPOINT
                // ========================
                Permissions.Endpoints.Token,

                // ========================
                // 🔹 GRANT TYPES
                // ========================
                Permissions.GrantTypes.Password,
                Permissions.GrantTypes.RefreshToken,
                Permissions.Endpoints.Revocation,

                // Permissions.Prefixes.GrantType + "phone_number_with_password",

                // ========================
                // 🔹 SCOPES
                // ========================
                Permissions.Prefixes.Scope + "openid",
                Permissions.Prefixes.Scope + "profile",
                Permissions.Prefixes.Scope + "email",
                Permissions.Prefixes.Scope + "roles",
                Permissions.Prefixes.Scope + "offline_access",
                Permissions.Prefixes.Scope + "app_api",
                Permissions.Prefixes.Scope + "cc_api"
            }
        };

        var existing = await manager.FindByClientIdAsync(clientId, ct);
        if (existing is null)
            await manager.CreateAsync(descriptor, ct);
        else
            await manager.UpdateAsync(existing, descriptor, ct);
    }

    // ── Scopes ───────────────────────────────────────────────────────────────
    private static async Task SeedScopesAsync(
        IServiceProvider serviceProvider,
        CancellationToken ct)
    {
        var scopeManager = serviceProvider.GetRequiredService<IOpenIddictScopeManager>();

        await EnsureScopeAsync(scopeManager, new OpenIddictScopeDescriptor
        {
            Name = "app_api",
            DisplayName = "App API",
            Resources = { "app_api" }
        }, ct);

        await EnsureScopeAsync(scopeManager, new OpenIddictScopeDescriptor
        {
            Name = "roles",
            DisplayName = "Roles"
        }, ct);

        await EnsureScopeAsync(scopeManager, new OpenIddictScopeDescriptor
        {
            Name = "email",
            DisplayName = "Email address"
        }, ct);

        await EnsureScopeAsync(scopeManager, new OpenIddictScopeDescriptor
        {
            Name = "profile",
            DisplayName = "Profile"
        }, ct);

        await EnsureScopeAsync(scopeManager, new OpenIddictScopeDescriptor
        {
            Name = "offline_access",
            DisplayName = "Offline access"
        }, ct);
    }

    // ── Helper — create if not exists, skip if already present ────────────────────
    private static async Task EnsureScopeAsync(
        IOpenIddictScopeManager manager,
        OpenIddictScopeDescriptor descriptor,
        CancellationToken ct)
    {
        if (await manager.FindByNameAsync(descriptor.Name!, ct) is null)
            await manager.CreateAsync(descriptor, ct);
    }
}