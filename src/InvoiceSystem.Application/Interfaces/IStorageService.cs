namespace InvoiceSystem.Application.Interfaces;

public interface IStorageService
{
    Task SaveTextFileAsync(string key, string content);
    string GeneratePreSignedUrl(string key, TimeSpan expiration);
}
