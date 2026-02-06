# Amaris Technical Test - Azure Functions with Kafka (.NET 8)

This project demonstrates an Azure Functions V4 application with:
- **Producer Function**: HTTP-triggered function that generates fake purchase orders using Bogus and publishes them to Kafka
- **Consumer Function**: Timer-triggered function (every 5 seconds) that consumes messages from Kafka and saves them to an in-memory SQL database
- **Query Function**: HTTP-triggered function to retrieve all stored orders

## Architecture

```
HTTP Request → Producer Function → Kafka Topic (purchase-orders) → Consumer Function → In-Memory SQL DB
                   ↓                                                        ↓
              Bogus (Fake Data)                                    EF Core In-Memory
```

## Prerequisites

- **.NET 8.0 SDK (LTS)** - Already installed (8.0.120)
- **Docker Desktop** - For running Kafka locally
- **Azure Functions Core Tools v4** - **REQUIRED** (installed: 4.6.0)

### Install Azure Functions Core Tools (if not installed)

```bash
brew tap azure/functions
brew install azure-functions-core-tools@4
```

Verify installation:
```bash
func --version  # Should show 4.6.0 or higher
```
### 1. Start Kafka

Docker Compose:
```bash
docker-compose up -d
```

Wait 10-15 seconds for Kafka to be ready, then verify:
```bash
docker-compose ps
# Should show kafka and zookeeper as "Up"
```

### 2. Build the Project

```bash
cd Amaris.TechnicalTest
dotnet restore
dotnet build
```

### 3. Run the Azure Functions

⚠️ **IMPORTANT: You MUST use `func start`, NOT `dotnet run`**

```bash
cd Amaris.TechnicalTest
func start
```

❌ **DO NOT USE:**
```bash
dotnet run  # This will cause gRPC errors
```

The functions will start on **`http://localhost:7071`** (default Azure Functions port)

## API Endpoints

### Create Purchase Orders (Producer)
```bash
# Create 1 order
curl -X POST http://localhost:7071/api/orders

# Create 10 orders
curl -X POST "http://localhost:7071/api/orders?count=10"

# GET also works
curl "http://localhost:7071/api/orders?count=5"
```

Response example:
```json
{
  "message": "Generated and published 10 out of 10 orders",
  "orders": [
    {
      "orderId": "a1b2c3d4-...",
      "customerName": "John Doe",
      "totalAmount": 1234.56,
      "status": "Pending",
      "itemCount": 3
    }
  ]
}
```

### Retrieve All Orders (Query)
```bash
curl http://localhost:7071/api/orders/all
```

Response example:
```json
{
  "count": 10,
  "totalValue": 12345.67,
  "orders": [
    {
      "orderId": "a1b2c3d4-...",
      "customerName": "John Doe",
      "customerEmail": "john.doe@example.com",
      "orderDate": "2026-01-15T10:30:00",
      "totalAmount": 1234.56,
      "status": "Pending",
      "shippingAddress": "123 Main St, City, State",
      "items": [
        {
          "productName": "Ergonomic Keyboard",
          "quantity": 2,
          "unitPrice": 89.99,
          "subtotal": 179.98
        }
      ]
    }
  ]
}
```

## How It Works

1. **Producer Function** (`CreatePurchaseOrder`):
   - Receives HTTP request (GET or POST)
   - Uses Bogus to generate realistic purchase order data
   - Publishes JSON to Kafka topic `purchase-orders`
   - Returns generated orders to caller

2. **Consumer Function** (`ConsumeOrders`):
   - Runs every 5 seconds (timer trigger)
   - Polls Kafka for new messages
   - Deserializes purchase orders
   - Saves to in-memory database using EF Core
   - Commits offset after successful save

3. **Query Function** (`GetPurchaseOrders`):
   - HTTP GET endpoint
   - Retrieves all orders from in-memory database
   - Returns orders with items and calculated totals

## Purchase Order Model

The application generates realistic purchase order data using **Bogus** library:

### PurchaseOrder
```csharp
{
  "orderId": "Guid",              // Unique identifier
  "customerName": "string",       // Fake full name (e.g., "Monserrate Kohler")
  "customerEmail": "string",      // Fake email (e.g., "email@example.com")
  "orderDate": "DateTime",        // Recent date (last 30 days)
  "totalAmount": "decimal",       // Calculated from items
  "shippingAddress": "string",    // Fake full address
  "status": "string",            // Random: "Pending", "Processing", "Shipped", "Delivered"
  "items": "List<OrderItem>"     // 1-5 random items
}
```

### OrderItem
```csharp
{
  "id": "Guid",                   // Unique identifier
  "productName": "string",        // Fake product (e.g., "Ergonomic Keyboard")
  "quantity": "int",              // Random 1-10
  "unitPrice": "decimal"          // Random $10-$1000
}
```

### Example Generated Data
```json
{
  "orderId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "customerName": "Monserrate Kohler",
  "customerEmail": "monserrate.kohler@example.com",
  "orderDate": "2026-01-15T10:30:00",
  "totalAmount": 2847.32,
  "shippingAddress": "123 Fake Street, Springfield, IL 62701",
  "status": "Processing",
  "items": [
    {
      "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
      "productName": "Ergonomic Keyboard",
      "quantity": 3,
      "unitPrice": 89.99
    },
    {
      "id": "1f3d5b2a-8c4e-4f1a-9d7e-6b5c4a3d2e1f",
      "productName": "Wireless Mouse",
      "quantity": 2,
      "unitPrice": 1299.99
    }
  ]
}
```

## Stop Kafka

```bash
docker-compose down
```

To remove volumes as well:
```bash
docker-compose down -v
```

## Project Structure

```
Amaris.TechnicalTest/
├── Data/
│   └── PurchaseOrderDbContext.cs      # EF Core DbContext
├── Functions/
│   ├── ProducerFunction.cs            # HTTP Producer
│   └── ConsumerFunction.cs            # Kafka Consumer & Query
├── Models/
│   └── PurchaseOrder.cs               # Domain models
├── Services/
│   ├── KafkaProducerService.cs        # Kafka producer wrapper
│   └── PurchaseOrderGenerator.cs      # Bogus data generator
├── Program.cs                         # DI configuration
└── host.json                          # Functions host config
```

## Technologies Used

- **Azure Functions V4** (.NET 8 Isolated Worker)
- **Confluent.Kafka** (2.6.1) - Kafka client
- **Bogus** (35.6.1) - Realistic fake data generation
- **Entity Framework Core In-Memory** (8.0.11) - In-memory database
- **Newtonsoft.Json** (13.0.3) - JSON serialization
- **Docker Compose** - Local Kafka/Zookeeper orchestration
- **Azure Functions Core Tools** (4.6.0) - Local development runtime

## NuGet Packages (.NET 8 Compatible)

```xml
<PackageReference Include="Microsoft.Azure.Functions.Worker" Version="1.21.0"/>
<PackageReference Include="Microsoft.Azure.Functions.Worker.Extensions.Http" Version="3.1.0"/>
<PackageReference Include="Microsoft.Azure.Functions.Worker.Extensions.Timer" Version="4.3.0"/>
<PackageReference Include="Microsoft.Azure.Functions.Worker.Sdk" Version="1.16.4"/>
<PackageReference Include="Bogus" Version="35.6.1"/>
<PackageReference Include="Confluent.Kafka" Version="2.6.1"/>
<PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="8.0.11"/>
<PackageReference Include="Newtonsoft.Json" Version="13.0.3"/>
```

## Important Notes

- **Always use `func start`, never `dotnet run`** - See `SOLUCION_FINAL.md` for explanation
- The in-memory database is cleared when the application restarts
- Consumer processes one message every 5 seconds to demonstrate the flow
- Maximum 100 orders per producer request (configurable in code)
- All operations are logged to console
- Project migrated from .NET 9 to .NET 8 LTS - See `MIGRATION_NET8.md`

## Documentation Files

| File | Description |
|------|-------------|
| **`README.md`** | This file - Main documentation |