namespace InvoiceSystem.Application.Interfaces;

public interface INotificationService
{
    Task PublishInvoiceCreatedEventAsync(Guid invoiceId, decimal amount);
}
