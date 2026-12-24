namespace ElectronicStore.Models;

// Товар (таблица products)
public partial class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string Unit { get; set; } = "шт.";
    public string StockInfo => $"{StockQuantity} {Unit}";
    public string PriceInfo => $"{Price:0.00} ₽/{Unit}";
    public int CategoryId { get; set; }

    public virtual Category Category { get; set; } = null!;
}
