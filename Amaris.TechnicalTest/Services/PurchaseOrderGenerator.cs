using Amaris.TechnicalTest.Models;
using Bogus;

namespace Amaris.TechnicalTest.Services;

public class PurchaseOrderGenerator
{
    private readonly Faker<OrderItem> _orderItemFaker;
    private readonly Faker<PurchaseOrder> _purchaseOrderFaker;

    public PurchaseOrderGenerator()
    {
        _orderItemFaker = new Faker<OrderItem>()
            .RuleFor(o => o.Id, f => Guid.NewGuid())
            .RuleFor(o => o.ProductName, f => f.Commerce.ProductName())
            .RuleFor(o => o.Quantity, f => f.Random.Int(1, 10))
            .RuleFor(o => o.UnitPrice, f => f.Finance.Amount(10, 1000));

        _purchaseOrderFaker = new Faker<PurchaseOrder>()
            .RuleFor(o => o.OrderId, f => Guid.NewGuid())
            .RuleFor(o => o.CustomerName, f => f.Name.FullName())
            .RuleFor(o => o.CustomerEmail, f => f.Internet.Email())
            .RuleFor(o => o.OrderDate, f => f.Date.Recent(30))
            .RuleFor(o => o.ShippingAddress, f => f.Address.FullAddress())
            .RuleFor(o => o.Status, f => f.PickRandom("Pending", "Processing", "Shipped", "Delivered"))
            .RuleFor(o => o.Items, f => _orderItemFaker.Generate(f.Random.Int(1, 5)))
            .RuleFor(o => o.TotalAmount, (f, o) => o.Items.Sum(item => item.Quantity * item.UnitPrice));
    }

    public PurchaseOrder Generate()
    {
        return _purchaseOrderFaker.Generate();
    }

    public List<PurchaseOrder> Generate(int count)
    {
        return _purchaseOrderFaker.Generate(count);
    }
}
