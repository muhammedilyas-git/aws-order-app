using Dapper;
using InvoiceSystem.Application.Interfaces;
using InvoiceSystem.Domain.Entities;
using Microsoft.Data.SqlClient;

namespace InvoiceSystem.Infrastructure.Data;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly string _masterConnectionString;
    private readonly string _appConnectionString;

    public InvoiceRepository(string connectionString)
    {
        _masterConnectionString = connectionString;
        _appConnectionString = connectionString.Replace("Database=master", "Database=AppDb", StringComparison.OrdinalIgnoreCase);
    }

    public async Task EnsureDatabaseInitializedAsync()
    {
        using var masterConnection = new SqlConnection(_masterConnectionString);
        var dbExists = await masterConnection.ExecuteScalarAsync<bool>("SELECT CAST(CASE WHEN DB_ID('AppDb') IS NOT NULL THEN 1 ELSE 0 END AS BIT)");
        if (!dbExists)
        {
            await masterConnection.ExecuteAsync("CREATE DATABASE AppDb");
        }

        using var connection = new SqlConnection(_appConnectionString);
        var tableExists = await connection.ExecuteScalarAsync<bool>("SELECT CAST(CASE WHEN OBJECT_ID('Invoices', 'U') IS NOT NULL THEN 1 ELSE 0 END AS BIT)");
        if (!tableExists)
        {
            var createTableQuery = @"
                CREATE TABLE Invoices (
                    Id UNIQUEIDENTIFIER PRIMARY KEY,
                    CustomerName NVARCHAR(255),
                    Amount DECIMAL(18,2),
                    OrderDate DATETIME,
                    S3ObjectKey NVARCHAR(255)
                )";
            await connection.ExecuteAsync(createTableQuery);
        }
    }

    public async Task CreateAsync(Invoice invoice)
    {
        using var connection = new SqlConnection(_appConnectionString);
        var insertQuery = @"INSERT INTO Invoices (Id, CustomerName, Amount, OrderDate, S3ObjectKey) 
                            VALUES (@Id, @CustomerName, @Amount, @OrderDate, @S3ObjectKey)";
        await connection.ExecuteAsync(insertQuery, invoice);
    }

    public async Task<IEnumerable<Invoice>> GetAllAsync()
    {
        using var connection = new SqlConnection(_appConnectionString);
        return await connection.QueryAsync<Invoice>("SELECT * FROM Invoices ORDER BY OrderDate DESC");
    }

    public async Task<Invoice?> GetByIdAsync(Guid id)
    {
        using var connection = new SqlConnection(_appConnectionString);
        return await connection.QuerySingleOrDefaultAsync<Invoice>("SELECT * FROM Invoices WHERE Id = @Id", new { Id = id });
    }
}
