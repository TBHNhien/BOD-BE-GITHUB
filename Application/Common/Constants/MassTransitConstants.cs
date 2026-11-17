namespace Application.Common.Constants;

public static class MassTransitConstants
{
    private const string QueueName = "dat_crm_cc";
    public static readonly string EmailQueueName = $"{QueueName}_mail";
}