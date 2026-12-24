namespace ElectronicStore.Models;

// Отображаемые свойства заказа (частичный класс — логика БД в Order.cs)
public partial class Order
{
    // Итоговая сумма заказа
    public decimal Total => OrderItems?.Sum(i => i.Quantity * i.Price) ?? 0m;

    // Контакты покупателя одной строкой для списка
    public string CustomerInfo =>
        Customer is null ? "—" : $"{Customer.Name} · {Customer.Phone}";

    // Русское название статуса (значения в БД: new, paid, shipped, cancelled)
    public string StatusTitle => Status switch
    {
        "new" => "Новый",
        "paid" => "Оплачен",
        "shipped" => "Отправлен",
        "cancelled" => "Отменён",
        _ => Status
    };

    // Цвет бейджа статуса
    public Color StatusColor => Status switch
    {
        "new" => Color.FromArgb("#0F6CBD"),
        "paid" => Color.FromArgb("#CA5010"),
        "shipped" => Color.FromArgb("#107C10"),
        "cancelled" => Color.FromArgb("#C42B1C"),
        _ => Color.FromArgb("#616161")
    };

    // Дата заказа коротко
    public string DateInfo => OrderDate.ToString("dd.MM.yyyy HH:mm");

    // Просроченный заказ: ожидает обработки дольше 3 дней
    // (статусы «Новый»/«Оплачен» и дата раньше, чем 3 дня назад)
    public bool IsOverdue =>
        (Status == "new" || Status == "paid") &&
        OrderDate < DateTime.Now.AddDays(-3);

    // Цвет строки: просроченные заказы подсвечиваются красным
    public Color RowColor => IsOverdue
        ? Color.FromArgb("#FDE7E9")
        : Colors.Transparent;

    // Имя ответственного менеджера (если заказ привязан)
    public string ManagerName => Manager?.FullName ?? "—";

    // Привязан ли заказ к менеджеру
    public bool HasManager => ManagerId is not null;
}
