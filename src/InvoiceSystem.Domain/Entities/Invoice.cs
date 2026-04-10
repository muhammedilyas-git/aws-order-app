namespace InvoiceSystem.Domain.Entities;

public class Invoice
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime OrderDate { get; set; }
    public string S3ObjectKey { get; set; } = string.Empty;
}
