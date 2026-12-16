using System.Text.Json;
using VisionErp.DocumentManagement.Models;

namespace VisionErp.DocumentManagement.Services;

public interface IPurchaseOrderRepository
{
    PurchaseOrder? Get(string poNumber);
    PurchaseOrder GetDefault();
}

/// <summary>Loads the sample purchase order from Data/purchase-order.json.</summary>
public class PurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly Lazy<PurchaseOrder> _order;

    public PurchaseOrderRepository(IWebHostEnvironment env)
    {
        var path = Path.Combine(env.ContentRootPath, "Data", "purchase-order.json");
        _order = new Lazy<PurchaseOrder>(() =>
            JsonSerializer.Deserialize<PurchaseOrder>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("purchase-order.json is empty."));
    }

    public PurchaseOrder GetDefault() => _order.Value;

    public PurchaseOrder? Get(string poNumber) =>
        string.Equals(_order.Value.PoNumber, poNumber, StringComparison.OrdinalIgnoreCase) ? _order.Value : null;
}
