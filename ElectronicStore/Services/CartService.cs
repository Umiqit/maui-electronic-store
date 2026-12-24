using System.Collections.ObjectModel;
using ElectronicStore.Models;

namespace ElectronicStore.Services;

// Корзина покупателя (в памяти на время сеанса приложения).
// Хранит позиции, пересчитывает итоги и уведомляет интерфейс об изменениях.
public static class CartService
{
    public static ObservableCollection<CartItem> Items { get; } = new();

    public static int TotalCount => Items.Sum(i => i.Quantity);
    public static decimal TotalPrice => Items.Sum(i => i.LineTotal);

    // Событие изменения состава/количества — подписываются кнопка корзины и страница корзины
    public static event Action? Changed;

    // Добавляет товар в корзину. Не даёт добавить больше, чем есть на складе.
    // Возвращает false, если свободного остатка недостаточно.
    public static bool Add(Product product)
    {
        var existing = Items.FirstOrDefault(i => i.Product.Id == product.Id);
        var inCart = existing?.Quantity ?? 0;

        if (inCart >= product.StockQuantity)
        {
            return false; // на складе столько же или меньше, сколько уже в корзине
        }

        if (existing is not null)
        {
            existing.Quantity++;
        }
        else
        {
            Items.Add(new CartItem(product, 1));
        }

        Changed?.Invoke();
        return true;
    }

    public static void SetQuantity(CartItem item, int quantity)
    {
        if (quantity <= 0)
        {
            Remove(item);
            return;
        }

        // Не больше, чем есть на складе
        item.Quantity = Math.Min(quantity, item.Product.StockQuantity);
        Changed?.Invoke();
    }

    public static void Remove(CartItem item)
    {
        Items.Remove(item);
        Changed?.Invoke();
    }

    public static void Clear()
    {
        Items.Clear();
        Changed?.Invoke();
    }
}
