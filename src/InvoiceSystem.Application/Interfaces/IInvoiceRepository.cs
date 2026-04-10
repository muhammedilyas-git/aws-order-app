using InvoiceSystem.Domain.Entities;

namespace InvoiceSystem.Application.Interfaces;

public interface IInvoiceRepository
{
    Task EnsureDatabaseInitializedAsync();
    Task CreateAsync(Invoice invoice);
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task<Invoice?> GetByIdAsync(Guid id);
}
