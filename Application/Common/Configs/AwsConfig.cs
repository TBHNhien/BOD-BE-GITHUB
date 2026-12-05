namespace Application.Common.Configs;

public class AwsConfig
{
    public S3StorageConfig? S3Storage { get; set; }

    public class S3StorageConfig
    {
        public required string Region { get; set; }
        public required string BucketName { get; set; }
        public required string AccessKey { get; set; }
        public required string SecretKey { get; set; }
    }
}