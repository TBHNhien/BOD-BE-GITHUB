namespace Application.Common.Configs;

public class AzureConfig
{   //require if need to use cloud
    public ApplicationInsightsConfig? ApplicationInsights { get; set; }
    public BlobStorageConfig? BlobStorage { get; set; }
    public ServiceBusConfig? ServiceBus { get; set; }
    public AzureAdConfig? AzureAd { get; set; }

    public class ApplicationInsightsConfig
    {
        public string? ConnectionString { get; set; }//require if need to use cloud
    }

    public class BlobStorageConfig
    {
        public required string ConnectionString { get; set; }
        public string? ContainerName { get; set; }
        public string? ProjectDocumentsContainerName { get; set; }
        public string? AccountingDocumentsContainerName { get; set; }
        public string? CompanyDocumentsContainerName { get; set; }
        public string? ProductDocumentsContainerName { get; set; }
        public string? AopDocumentsContainerName { get; set; }
        public string? AiChatImagesContainerName { get; set; }
    }

    public class ServiceBusConfig
    {
        public required string ConnectionString { get; set; }
        public required int RateMessageLimit { get; set; }
        public required int RateMessageLimitIntervalInSeconds { get; set; }
        public required int ConcurrentMessageLimit { get; set; }
    }

    public class AzureAdConfig
    {
        public required string Instance { get; set; }
        public required string TenantId { get; set; }
        public required string ClientId { get; set; }
        public required string Domain { get; set; }
        public required string Audience { get; set; }
        public required string ClientSecret { get; set; }
    }
}