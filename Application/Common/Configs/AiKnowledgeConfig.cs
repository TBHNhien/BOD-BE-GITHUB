namespace Application.Common.Configs;

/// <summary>
/// ContextHub connection behind the assistant's search_knowledge tool: IndexAiKnowledgeJob sends it the company document
/// library and the tool searches it. Without an API key the tool matches titles and summaries only.
/// </summary>
public class AiKnowledgeConfig
{
    public const string SectionName = "AiKnowledge";
    public const string DefaultIndexCronExpression = "0 0/30 * * * ?";
    public const string DefaultBaseUrl = "https://ctxhub.mebisoft.vn";

    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>
    /// Organization API key (chk_…) with the scopes context:query and ingest:write. Use an organization of its own per
    /// BOD environment: any other key of the organization can read every access level.
    /// </summary>
    public string? ApiKey { get; set; }

    public int SearchTimeoutSeconds { get; set; } = 20;
    public bool IndexEnabled { get; set; } = true;
    public string IndexCronExpression { get; set; } = DefaultIndexCronExpression;
    public int MaxDocumentsPerRun { get; set; } = 40;
}
