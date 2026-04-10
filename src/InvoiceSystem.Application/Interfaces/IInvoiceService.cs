using InvoiceSystem.Application.DTOs;
using InvoiceSystem.Domain.Entities;

namespace InvoiceSystem.Application.Interfaces;

public interface IInvoiceService
{
    Task EnsureInitializedAsync();
    Task<Invoice> CreateInvoiceAsync(CreateInvoiceRequest request);
    Task<IEnumerable<Invoice>> GetAllInvoicesAsync();
    Task<(Invoice? Invoice, string? DownloadUrl)> GetInvoiceWithPresignedUrlAsync(Guid id);
}
