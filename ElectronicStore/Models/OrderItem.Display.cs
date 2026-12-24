namespace ElectronicStore.Models;

// Отображаемые свойства позиции заказа (частичный класс)
public partial class OrderItem
{
    // Сумма позиции: количество × цена
    public decimal Sum => Quantity * Price;
}
