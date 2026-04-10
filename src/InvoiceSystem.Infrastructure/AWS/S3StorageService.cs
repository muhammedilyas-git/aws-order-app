using Amazon.S3;
using Amazon.S3.Model;
using InvoiceSystem.Application.Interfaces;

namespace InvoiceSystem.Infrastructure.AWS;

public class S3StorageService : IStorageService
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;

    public S3StorageService(IAmazonS3 s3Client, string bucketName)
    {
        _s3Client = s3Client;
        _bucketName = bucketName;
    }

    public async Task SaveTextFileAsync(string key, string content)
    {
        var putRequest = new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = key,
            ContentBody = content
        };
        await _s3Client.PutObjectAsync(putRequest);
    }

    public string GeneratePreSignedUrl(string key, TimeSpan expiration)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key = key,
            Expires = DateTime.UtcNow.Add(expiration)
        };
        return _s3Client.GetPreSignedURL(request);
    }
}
