using InvoiceSystem.Application.DTOs;
using InvoiceSystem.Application.Interfaces;
using InvoiceSystem.Domain.Entities;

namespace InvoiceSystem.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _repository;
    private readonly IStorageService _storageService;
    private readonly INotificationService _notificationService;

    public InvoiceService(
        IInvoiceRepository repository, 
        IStorageService storageService, 
        INotificationService notificationService)
    {
        _repository = repository;
        _storageService = storageService;
        _notificationService = notificationService;
    }

    public Task EnsureInitializedAsync() => _repository.EnsureDatabaseInitializedAsync();

    public async Task<Invoice> CreateInvoiceAsync(CreateInvoiceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.Amount <= 0)
        {
            throw new ArgumentException("Invalid request payload");
        }

        var newInvoice = new Invoice
        {
            Id = Guid.NewGuid(),
            CustomerName = request.CustomerName,
            Amount = request.Amount,
            OrderDate = DateTime.UtcNow,
            S3ObjectKey = $"invoices/receipt-{Guid.NewGuid()}.txt"
        };

        // 1. Save to Storage
        var receiptText = $"INVOICE RECEIPT\n----------------\nID: {newInvoice.Id}\nCustomer: {newInvoice.CustomerName}\nAmount: ${newInvoice.Amount}\nDate: {newInvoice.OrderDate}";
        await _storageService.SaveTextFileAsync(newInvoice.S3ObjectKey, receiptText);

        // 2. Save to DB
        await _repository.CreateAsync(newInvoice);

        // 3. Publish Event
        await _notificationService.PublishInvoiceCreatedEventAsync(newInvoice.Id, newInvoice.Amount);

        return newInvoice;
    }

    public Task<IEnumerable<Invoice>> GetAllInvoicesAsync()
    {
        return _repository.GetAllAsync();
    }

    public async Task<(Invoice? Invoice, string? DownloadUrl)> GetInvoiceWithPresignedUrlAsync(Guid id)
    {
        var invoice = await _repository.GetByIdAsync(id);
        if (invoice == null) return (null, null);

        var url = _storageService.GeneratePreSignedUrl(invoice.S3ObjectKey, TimeSpan.FromHours(1));
        return (invoice, url);
    }
}
