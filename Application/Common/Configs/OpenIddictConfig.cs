namespace Application.Common.Configs;

public class OpenIddictConfig
{
    public Clients Clients { get; set; } = new();
}

public class Clients
{
    public OpenIddictClientConfig CoreClient { get; set; } = new();
}

public class OpenIddictClientConfig
{
    public string ClientId { get; set; } = default!;
    public string ClientSecret { get; set; } = default!;
    public string Scope { get; set; } = default!;
    public string GrantType { get; set; } = default!;
}