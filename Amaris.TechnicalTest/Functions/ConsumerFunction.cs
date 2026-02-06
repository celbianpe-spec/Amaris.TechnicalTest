using Amaris.TechnicalTest.Data;
using Amaris.TechnicalTest.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Confluent.Kafka;
using System.Net;

namespace Amaris.TechnicalTest.Functions;

public class ConsumerFunction
{
    private readonly ILogger<ConsumerFunction> _logger;
    private readonly PurchaseOrderDbContext _dbContext;

    public ConsumerFunction(
        ILogger<ConsumerFunction> logger,
        PurchaseOrderDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    [Function("ConsumeOrders")]
    public async Task Run([TimerTrigger("*/5 * * * * *")] TimerInfo timer)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = "localhost:9092",
            GroupId = "purchase-order-consumer-group",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            SessionTimeoutMs = 6000
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe("purchase-orders");

        try
        {
            // Poll for messages with timeout
            var consumeResult = consumer.Consume(TimeSpan.FromSeconds(2));

            if (consumeResult != null && !consumeResult.IsPartitionEOF)
            {
                _logger.LogInformation($"Received message at offset {consumeResult.Offset}");

                var order = JsonConvert.DeserializeObject<PurchaseOrder>(consumeResult.Message.Value);

                if (order != null)
                {
                    _logger.LogInformation($"Processing order {order.OrderId} for {order.CustomerName}");

                    await _dbContext.PurchaseOrders.AddAsync(order);
                    await _dbContext.SaveChangesAsync();

                    consumer.Commit(consumeResult);

                    _logger.LogInformation(
                        $"Saved order {order.OrderId} to database. Total: ${order.TotalAmount:F2}, Items: {order.Items.Count}");
                }
            }
        }
        catch (ConsumeException ex)
        {
            _logger.LogError(ex, "Error consuming message from Kafka");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Kafka message");
        }
        finally
        {
            consumer.Close();
        }
    }

    [Function("GetPurchaseOrders")]
    public async Task<HttpResponseData> GetOrders(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders/all")] HttpRequestData req)
    {
        _logger.LogInformation("Retrieving all purchase orders from database");

        var orders = await _dbContext.PurchaseOrders
            .Include(o => o.Items)
            .ToListAsync();

        _logger.LogInformation($"Retrieved {orders.Count} orders from database");

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            count = orders.Count,
            totalValue = orders.Sum(o => o.TotalAmount),
            orders = orders.Select(o => new
            {
                o.OrderId,
                o.CustomerName,
                o.CustomerEmail,
                o.OrderDate,
                o.TotalAmount,
                o.Status,
                o.ShippingAddress,
                Items = o.Items.Select(i => new
                {
                    i.ProductName,
                    i.Quantity,
                    i.UnitPrice,
                    Subtotal = i.Quantity * i.UnitPrice
                })
            })
        });
        return response;
    }
}
