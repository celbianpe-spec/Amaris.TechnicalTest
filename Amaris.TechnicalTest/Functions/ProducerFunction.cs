using Amaris.TechnicalTest.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Amaris.TechnicalTest.Functions;

public class ProducerFunction
{
    private readonly ILogger<ProducerFunction> _logger;
    private readonly KafkaProducerService _kafkaProducer;
    private readonly PurchaseOrderGenerator _orderGenerator;

    public ProducerFunction(
        ILogger<ProducerFunction> logger,
        KafkaProducerService kafkaProducer,
        PurchaseOrderGenerator orderGenerator)
    {
        _logger = logger;
        _kafkaProducer = kafkaProducer;
        _orderGenerator = orderGenerator;
    }

    [Function("CreatePurchaseOrder")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", "get", Route = "orders")] HttpRequestData req)
    {
        _logger.LogInformation("Creating new purchase order");

        try
        {
            // Parse count from query string (default to 1)
            var query = req.Url.Query;
            var countStr = "1";
            if (!string.IsNullOrEmpty(query))
            {
                var queryParts = query.TrimStart('?').Split('&');
                var countParam = queryParts.FirstOrDefault(p => p.StartsWith("count="));
                if (countParam != null)
                {
                    countStr = countParam.Split('=')[1];
                }
            }
            var count = int.TryParse(countStr, out var c) ? c : 1;
            count = Math.Min(count, 100); // Max 100 orders per request

            var orders = _orderGenerator.Generate(count);
            var successCount = 0;

            foreach (var order in orders)
            {
                var success = await _kafkaProducer.PublishOrderAsync(order);
                if (success)
                {
                    successCount++;
                    _logger.LogInformation($"Published order {order.OrderId} to Kafka");
                }
                else
                {
                    _logger.LogError($"Failed to publish order {order.OrderId}");
                }
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new
            {
                message = $"Generated and published {successCount} out of {count} orders",
                orders = orders.Select(o => new
                {
                    o.OrderId,
                    o.CustomerName,
                    o.TotalAmount,
                    o.Status,
                    ItemCount = o.Items.Count
                })
            });
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating purchase order");
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync("Internal server error");
            return response;
        }
    }
}
