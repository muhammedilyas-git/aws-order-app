using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.SimpleNotificationService;
using InvoiceSystem.Application.DTOs;
using InvoiceSystem.Application.Interfaces;
using InvoiceSystem.Application.Services;
using InvoiceSystem.Infrastructure.AWS;
using InvoiceSystem.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace ApiBackend;

public class Function
{
    private readonly ServiceProvider _serviceProvider;

    public Function()
    {
        var services = new ServiceCollection();

        // Environment Variables
        var dbConnectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ?? "";
        var bucketName = Environment.GetEnvironmentVariable("S3_BUCKET_NAME") ?? "";
        var topicArn = Environment.GetEnvironmentVariable("SNS_TOPIC_ARN") ?? "";

        // AWS SDKs
        services.AddSingleton<IAmazonS3>(sp => new AmazonS3Client());
        services.AddSingleton<IAmazonSimpleNotificationService>(sp => new AmazonSimpleNotificationServiceClient());

        // Infrastructure
        services.AddTransient<IInvoiceRepository>(sp => new InvoiceRepository(dbConnectionString));
        services.AddTransient<IStorageService>(sp => new S3StorageService(sp.GetRequiredService<IAmazonS3>(), bucketName));
        services.AddTransient<INotificationService>(sp => new SnsNotificationService(sp.GetRequiredService<IAmazonSimpleNotificationService>(), topicArn));

        // Application
        services.AddTransient<IInvoiceService, InvoiceService>();

        _serviceProvider = services.BuildServiceProvider();
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        try
        {
            var invoiceService = _serviceProvider.GetRequiredService<IInvoiceService>();
            await invoiceService.EnsureInitializedAsync();

            var path = request.Path ?? "";
            var method = request.HttpMethod ?? "";

            if (method == "POST" && path.TrimEnd('/').EndsWith("invoices"))
            {
                var body = JsonSerializer.Deserialize<CreateInvoiceRequest>(request.Body ?? "{}", new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (body == null) return new APIGatewayProxyResponse { StatusCode = 400, Body = "Invalid body" };

                var result = await invoiceService.CreateInvoiceAsync(body);
                return new APIGatewayProxyResponse
                {
                    StatusCode = 201,
                    Body = JsonSerializer.Serialize(result),
                    Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
                };
            }
            
            if (method == "GET" && path.TrimEnd('/').EndsWith("invoices"))
            {
                var result = await invoiceService.GetAllInvoicesAsync();
                return new APIGatewayProxyResponse
                {
                    StatusCode = 200,
                    Body = JsonSerializer.Serialize(result),
                    Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
                };
            }
            
            if (method == "GET" && path.Contains("/invoices/"))
            {
                var idStr = path.Split('/').LastOrDefault();
                if (Guid.TryParse(idStr, out var id))
                {
                    var result = await invoiceService.GetInvoiceWithPresignedUrlAsync(id);
                    if (result.Invoice == null) return new APIGatewayProxyResponse { StatusCode = 404, Body = "Not Found" };

                    return new APIGatewayProxyResponse
                    {
                        StatusCode = 200,
                        Body = JsonSerializer.Serialize(new { invoice = result.Invoice, downloadUrl = result.DownloadUrl }),
                        Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
                    };
                }
            }

            return new APIGatewayProxyResponse { StatusCode = 404, Body = "Endpoint not found" };
        }
        catch (Exception ex)
        {
            context.Logger.LogError($"Error: {ex.Message}");
            return new APIGatewayProxyResponse { StatusCode = 500, Body = ex.Message };
        }
    }
}
