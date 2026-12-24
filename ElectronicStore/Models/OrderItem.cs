namespace ElectronicStore.Models;

// Позиция заказа (таблица order_items)
public partial class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string Unit { get; set; } = "шт.";
    public string QuantityInfo => $"{Quantity} {Unit}";
    public string PriceInfo => $"{Price:0.00} ₽/{Unit}";
    public decimal Price { get; set; }

    public virtual Order Order { get; set; } = null!;
    public virtual Product Product { get; set; } = null!;
}
