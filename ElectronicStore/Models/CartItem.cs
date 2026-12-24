using System.ComponentModel;
using ElectronicStore.Models;

namespace ElectronicStore.Models;

// Позиция корзины: товар + количество.
// Реализует INotifyPropertyChanged, чтобы интерфейс корзины
// пересчитывал суммы при изменении количества.
public class CartItem : INotifyPropertyChanged
{
    public Product Product { get; }

    private int quantity;
    public int Quantity
    {
        get => quantity;
        set
        {
            if (quantity == value)
            {
                return;
            }
            quantity = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Quantity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QuantityInfo)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LineTotal)));
        }
    }

    // Сумма по строке: цена × количество
    public string QuantityInfo => $"{Quantity} {Product.Unit}";
    public decimal LineTotal => Product.Price * Quantity;

    public event PropertyChangedEventHandler? PropertyChanged;

    public CartItem(Product product, int quantity)
    {
        Product = product;
        this.quantity = quantity;
    }
}
