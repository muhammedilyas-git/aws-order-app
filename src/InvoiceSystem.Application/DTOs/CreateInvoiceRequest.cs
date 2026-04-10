namespace InvoiceSystem.Application.DTOs;

public class CreateInvoiceRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
