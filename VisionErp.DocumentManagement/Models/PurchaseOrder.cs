namespace VisionErp.DocumentManagement.Models;

public class PurchaseOrder
{
    public string PoNumber { get; set; } = "";
    public DateTime OrderDate { get; set; }
    public string Currency { get; set; } = "USD";
    public Customer Customer { get; set; } = new();
    public List<PurchaseOrderItem> Items { get; set; } = new();

    public decimal Total => Items.Sum(i => i.LineTotal);
}

public class Customer
{
    public string Name { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Address { get; set; } = "";
}

public class PurchaseOrderItem
{
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}
