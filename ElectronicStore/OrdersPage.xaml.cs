using System.Collections.ObjectModel;
using System.Globalization;
using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

// Страница просмотра заказов для администратора и менеджера.
// Фильтры: статус, просроченные, фамилия покупателя, период дат, поиск,
// «мои заказы» (для менеджера). Детали заказа, смена статуса,
// автоматическая и ручная (админ) привязка заказа к менеджеру.
public partial class OrdersPage : ContentPage
{
    private readonly ShopContext shopContext = new();
    private List<AppUser> managers = new();
    private Order? selectedOrder;

    // Доступные статусы: значение в БД + русское название
    private static readonly (string Value, string Title)[] Statuses =
    {
        ("new", "Новый"),
        ("paid", "Оплачен"),
        ("shipped", "Отправлен"),
        ("cancelled", "Отменён"),
    };

    private int statusVersion;

    public OrdersPage()
    {
        CrashLog.Write("OrdersPage: конструктор");
        InitializeComponent();

        // Фильтр статусов: первый пункт — «Все статусы»
        var filterItems = new List<string> { "Все статусы" };
        filterItems.AddRange(Statuses.Select(s => s.Title));
        StatusPicker.ItemsSource = filterItems;
        StatusPicker.SelectedIndex = 0;

        // Пикер смены статуса в деталях заказа
        DetailsStatusPicker.ItemsSource = Statuses.Select(s => s.Title).ToList();

        // Режим менеджера: по умолчанию показываем только его заказы
        var isManager = AuthService.CurrentUser?.Role == "manager";
        MyClientsCheck.IsChecked = isManager;
        MyClientsCheck.IsVisible = isManager;
        MyClientsLabel.IsVisible = isManager;
        MyClientsLabel.Text = isManager
            ? "Мои заказы"
            : "Мои заказы (для менеджера)";
        if (AuthService.CurrentUser is not null)
        {
            SubtitleLabel.Text = isManager
                ? $"Менеджер: {AuthService.CurrentUser.FullName}"
                : "Просмотр и обработка заказов магазина";
        }

        // Админу в деталях заказа доступно переназначение менеджера
        ManagerAssignPanel.IsVisible = AuthService.IsAdmin;
        if (AuthService.IsAdmin)
        {
            managers = shopContext.Users
                .Where(u => u.Role == "manager")
                .OrderBy(u => u.FullName)
                .ToList();
            var managerItems = new List<string> { "— без менеджера —" };
            managerItems.AddRange(managers.Select(m => $"{m.FullName} ({m.Login})"));
            ManagerPicker.ItemsSource = managerItems;
            ManagerPicker.SelectedIndex = 0;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        CrashLog.Write("OrdersPage: OnAppearing");
        LoadOrders();
    }

    // Загрузка заказов с покупателями, менеджерами и позициями
    private List<Order> QueryOrders()
    {
        return shopContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Manager)
            .Include(o => o.OrderItems).ThenInclude(i => i.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToList();
    }

    private void LoadOrders()
    {
        try
        {
            var orders = QueryOrders();
            ApplyFilters(orders);
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("OrdersPage.LoadOrders", ex);
            MainThread.BeginInvokeOnMainThread(async () =>
                await DisplayAlertAsync("Ошибка подключения к базе данных",
                    $"Проверьте, что PostgreSQL запущен и база shopdb доступна.\n\n{ex.Message}", "Ок"));
        }
    }

    // Применение всех фильтров: статус, просроченные, фамилия, период дат,
    // поисковая строка, «мои заказы»
    private void ApplyFilters(List<Order> orders)
    {
        // Фильтр по статусу (индекс 0 = все)
        var statusIndex = StatusPicker.SelectedIndex;
        if (statusIndex > 0 && statusIndex <= Statuses.Length)
        {
            var status = Statuses[statusIndex - 1].Value;
            orders = orders.Where(o => o.Status == status).ToList();
        }

        // Только просроченные (забыли отправить)
        if (OverdueOnlyCheck.IsChecked)
        {
            orders = orders.Where(o => o.IsOverdue).ToList();
        }

        // Фамилия / имя покупателя (регистронезависимо)
        var surname = SurnameEntry.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(surname))
        {
            orders = orders
                .Where(o => o.Customer != null &&
                    o.Customer.Name.Contains(surname, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Период дат оформления заказа
        if (TryParseDate(DateFromEntry.Text, out var dateFrom))
        {
            orders = orders.Where(o => o.OrderDate >= dateFrom).ToList();
        }
        if (TryParseDate(DateToEntry.Text, out var dateTo))
        {
            // «Дата до» включает весь день
            orders = orders.Where(o => o.OrderDate < dateTo.AddDays(1)).ToList();
        }

        // «Мои заказы» — только заказы текущего менеджера
        if (MyClientsCheck.IsChecked && AuthService.CurrentUser is { } user)
        {
            orders = orders.Where(o => o.ManagerId == user.Id).ToList();
        }

        // Поиск: покупатель, телефон или номер заказа
        var search = SearchBar.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            if (int.TryParse(search, out var orderId))
            {
                orders = orders
                    .Where(o =>
                        o.Id == orderId ||
                        (o.Customer != null &&
                         (o.Customer.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                          (o.Customer.Phone ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))))
                    .ToList();
            }
            else
            {
                orders = orders
                    .Where(o => o.Customer != null &&
                        (o.Customer.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                         (o.Customer.Phone ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }
        }

        collectionView.ItemsSource = new ObservableCollection<Order>(orders);

        var total = orders.Sum(o => o.Total);
        var overdueCount = orders.Count(o => o.IsOverdue);
        SummaryLabel.Text = overdueCount > 0
            ? $"Заказов: {orders.Count} · На сумму: {total:0.00} ₽ · Просрочено: {overdueCount}"
            : $"Заказов: {orders.Count} · На сумму: {total:0.00} ₽";
    }

    private static bool TryParseDate(string? text, out DateTime date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        return DateTime.TryParseExact(text.Trim(),
            new[] { "dd.MM.yyyy", "dd.MM.yy", "dd.MM.yyyy HH:mm", "yyyy-MM-dd" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    // Выбор заказа — показ деталей (позиции, контакты, смена статуса)
    private void collectionView_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (collectionView.SelectedItem is not Order order)
        {
            return;
        }

        SoundService.PlayClick();
        selectedOrder = order;

        DetailsTitle.Text = $"Заказ №{order.Id} от {order.DateInfo}";
        DetailsCustomer.Text = order.Customer is null
            ? "Покупатель: —"
            : $"Покупатель: {order.Customer.Name} · {order.Customer.Phone} · {order.Customer.Email}";

        itemsView.ItemsSource = new ObservableCollection<OrderItem>(order.OrderItems);
        DetailsTotal.Text = $"Итого: {order.Total:0.00} ₽";

        var statusIndex = Array.FindIndex(Statuses, s => s.Value == order.Status);
        DetailsStatusPicker.SelectedIndex = statusIndex >= 0 ? statusIndex : 0;

        // Подсветка текущего менеджера в пикере (для админа)
        if (AuthService.IsAdmin && ManagerPicker.ItemsSource is List<string> managerItems)
        {
            var index = managers.FindIndex(m => m.Id == order.ManagerId) + 1;
            ManagerPicker.SelectedIndex = index >= 0 ? index : 0;
        }

        if (!DetailsPanel.IsVisible)
        {
            DetailsPanel.IsVisible = true;
            DetailsPanel.Opacity = 0;
            DetailsPanel.TranslationY = 16;
            _ = Task.WhenAll(
                DetailsPanel.FadeToAsync(1, 250, Easing.CubicOut),
                DetailsPanel.TranslateToAsync(0, 0, 250, Easing.CubicOut));
        }
    }

    private void CloseDetails_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        DetailsPanel.IsVisible = false;
        collectionView.SelectedItem = null;
        selectedOrder = null;
    }

    // Смена статуса заказа (доступна и администратору, и менеджеру).
    // Если статус меняет менеджер — заказ автоматически закрепляется за ним.
    private async void SaveStatus_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (selectedOrder is null || DetailsStatusPicker.SelectedIndex < 0)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Статус", "Выберите заказ и новый статус", "Ок");
            return;
        }

        var newStatus = Statuses[DetailsStatusPicker.SelectedIndex].Value;
        if (newStatus == selectedOrder.Status)
        {
            SoundService.PlayError();
            ShowStatus("Статус не изменился", Color.FromArgb("#CA5010"));
            return;
        }

        try
        {
            using var db = new ShopContext();
            var order = db.Orders
                .FirstOrDefault(o => o.Id == selectedOrder.Id);
            if (order is null)
            {
                SoundService.PlayError();
                await DisplayAlertAsync("Ошибка", "Заказ не найден в базе", "Ок");
                return;
            }

            if (AuthService.CurrentUser is { Role: "manager" } current && order.ManagerId is int assigned && assigned != current.Id)
            {
                await DisplayAlertAsync("Заказ", "Заказ закреплён за другим менеджером", "Ок");
                return;
            }
            order.Status = newStatus;

            // Менеджер, обработавший заказ, закрепляет заказ за собой
            // (один раз: если заказ ещё ни за кем не закреплён)
            if (AuthService.CurrentUser is { Role: "manager" } manager &&
                order.ManagerId is null)
            {
                order.ManagerId = manager.Id;
            }

            db.SaveChanges();

            SoundService.PlaySuccess();
            CrashLog.Write($"OrdersPage: заказ №{order.Id} → статус {newStatus}");
            ShowStatus($"Заказ №{order.Id}: статус «{Statuses[DetailsStatusPicker.SelectedIndex].Title}» сохранён",
                Color.FromArgb("#107C10"));

            CloseDetails_Clicked(null, EventArgs.Empty);
            LoadOrders();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("OrdersPage.SaveStatus", ex);
            await DisplayAlertAsync("Ошибка сохранения статуса", ex.Message, "Ок");
        }
    }

    // Переназначение ответственного менеджера заказу (только администратор)
    private async void AssignManager_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (!AuthService.IsAdmin)
        {
            SoundService.PlayError();
            return;
        }

        if (selectedOrder is null || ManagerPicker.SelectedIndex < 0)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Менеджер", "Выберите заказ и менеджера", "Ок");
            return;
        }

        try
        {
            using var db = new ShopContext();
            var order = db.Orders.FirstOrDefault(o => o.Id == selectedOrder.Id);
            if (order is null)
            {
                SoundService.PlayError();
                await DisplayAlertAsync("Ошибка", "Заказ не найден в базе", "Ок");
                return;
            }

            int? managerId = null;
            if (ManagerPicker.SelectedIndex > 0)
                managerId = managers[ManagerPicker.SelectedIndex - 1].Id;

            order.ManagerId = managerId;
            db.SaveChanges();

            SoundService.PlaySuccess();
            CrashLog.Write($"OrdersPage: заказ №{order.Id} → менеджер id={managerId}");
            ShowStatus(managerId is null
                    ? $"Заказ №{order.Id} без менеджера"
                    : $"Заказ №{order.Id} назначен менеджеру",
                Color.FromArgb("#107C10"));

            CloseDetails_Clicked(null, EventArgs.Empty);
            LoadOrders();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("OrdersPage.AssignManager", ex);
            await DisplayAlertAsync("Ошибка назначения менеджера", ex.Message, "Ок");
        }
    }

    // Фильтр по статусу — применяется сразу при выборе
    private void StatusPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        LoadOrders();
    }

    private void RefreshButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        LoadOrders();
        ShowStatus("Данные обновлены", Color.FromArgb("#0F6CBD"));
    }

    private void SearchButton_SearchPressed(object? sender, EventArgs e)
    {
        SearchButton_Clicked(sender, e);
    }

    private void SearchButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        LoadOrders();
    }

    private void ResetButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        SearchBar.Text = string.Empty;
        SurnameEntry.Text = string.Empty;
        DateFromEntry.Text = string.Empty;
        DateToEntry.Text = string.Empty;
        StatusPicker.SelectedIndex = 0;
        OverdueOnlyCheck.IsChecked = false;
        MyClientsCheck.IsChecked = AuthService.CurrentUser?.Role == "manager";
        LoadOrders();
    }

    // Показ баннера статуса с анимацией
    private async void ShowStatus(string text, Color color)
    {
        var version = ++statusVersion;
        StatusLabel.Text = text;
        StatusLabel.TextColor = color;
        StatusLabel.Opacity = 0;
        StatusLabel.TranslationY = 8;

        await Task.WhenAll(
            StatusLabel.FadeToAsync(1, 200, Easing.CubicOut),
            StatusLabel.TranslateToAsync(0, 0, 200, Easing.CubicOut));

        await Task.Delay(1600);
        if (version != statusVersion)
        {
            return;
        }

        await Task.WhenAll(
            StatusLabel.FadeToAsync(0, 300, Easing.CubicIn),
            StatusLabel.TranslateToAsync(0, -6, 300, Easing.CubicIn));
    }
}
