using Amaris.TechnicalTest.Data;
using Amaris.TechnicalTest.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        // Register DbContext with In-Memory database
        services.AddDbContext<PurchaseOrderDbContext>(options =>
            options.UseInMemoryDatabase("PurchaseOrdersDb"));

        // Register Kafka Producer as Singleton
        services.AddSingleton<KafkaProducerService>();

        // Register Purchase Order Generator
        services.AddSingleton<PurchaseOrderGenerator>();
    })
    .Build();

await host.RunAsync();
