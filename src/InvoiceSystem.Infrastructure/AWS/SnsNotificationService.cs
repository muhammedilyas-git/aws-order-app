using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using InvoiceSystem.Application.Interfaces;

namespace InvoiceSystem.Infrastructure.AWS;

public class SnsNotificationService : INotificationService
{
    private readonly IAmazonSimpleNotificationService _snsClient;
    private readonly string _topicArn;

    public SnsNotificationService(IAmazonSimpleNotificationService snsClient, string topicArn)
    {
        _snsClient = snsClient;
        _topicArn = topicArn;
    }

    public async Task PublishInvoiceCreatedEventAsync(Guid invoiceId, decimal amount)
    {
        await _snsClient.PublishAsync(new PublishRequest
        {
            TopicArn = _topicArn,
            Message = $"New Invoice Created! ID: {invoiceId}, Amount: ${amount}"
        });
    }
}
