using ElectronicStore.Data;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

public class ManagerStatsPage : ContentPage
{
    private readonly DatePicker from = new() { Date = DateTime.Today.AddMonths(-1) };
    private readonly DatePicker to = new() { Date = DateTime.Today };
    private readonly VerticalStackLayout rows = new() { Spacing = 10 };
    private readonly Button export = new() { Text = "Экспорт Excel" };
    private List<ManagerRow> results = new();

    public ManagerStatsPage()
    {
        Title = "Статистика менеджеров";
        var refresh = new Button { Text = "Обновить" };
        refresh.Clicked += (_, _) => Load();
        export.Clicked += Export_Clicked;
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 12,
                Children =
                {
                    new Label { Text = AuthService.IsAdmin ? "Статистика по менеджерам" : "Моя статистика", FontSize = 24, FontAttributes = FontAttributes.Bold },
                    new Label { Text = "Дата оформления заказа: с" }, from,
                    new Label { Text = "по (включительно)" }, to,
                    refresh, export, rows
                }
            }
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Load();
    }

    private async void Load()
    {
        results.Clear();
        rows.Children.Clear();
        export.IsEnabled = false;
        try
        {
            if (AuthService.CurrentUser is not { Role: "admin" or "manager" } current) return;
            var start = DateTime.SpecifyKind(((DateTime?)from.Date ?? DateTime.Today).Date, DateTimeKind.Unspecified);
            var finish = DateTime.SpecifyKind(((DateTime?)to.Date ?? DateTime.Today).Date.AddDays(1), DateTimeKind.Unspecified);
            if (finish <= start)
            {
                await DisplayAlertAsync("Период", "Дата окончания должна быть не раньше начала.", "Ок");
                return;
            }

            using var db = new ShopContext();
            var managers = db.Users.AsNoTracking().Where(u => u.Role == "manager");
            if (!AuthService.IsAdmin) managers = managers.Where(u => u.Id == current.Id);
            var orders = db.Orders.AsNoTracking().Include(o => o.OrderItems)
                .Where(o => o.OrderDate >= start && o.OrderDate < finish);
            if (!AuthService.IsAdmin) orders = orders.Where(o => o.ManagerId == current.Id);
            var all = orders.ToList();
            foreach (var manager in managers.OrderBy(u => u.FullName).ToList())
                results.Add(Build($"{manager.FullName} ({manager.Login})", all.Where(o => o.ManagerId == manager.Id).ToList()));
            if (AuthService.IsAdmin)
                results.Add(Build("Без менеджера", all.Where(o => o.ManagerId == null).ToList()));

            foreach (var row in results)
            {
                rows.Children.Add(new Border
                {
                    Padding = 16, Stroke = Colors.LightGray,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 4,
                        Children =
                        {
                            new Label { Text = row.Name, FontSize = 17, FontAttributes = FontAttributes.Bold },
                            new Label { Text = $"Всего: {row.Total} · Новых, шт: {row.New} · Оплачено, шт: {row.Paid} · Отправлено, шт: {row.Shipped}" },
                            new Label { Text = $"Отменено, шт: {row.Cancelled} · Просрочено, шт: {row.Overdue}" },
                            new Label { Text = $"Оплачено и отправлено на сумму: {row.Revenue:0.00} ₽", TextColor = Color.FromArgb("#0F6CBD") }
                        }
                    }
                });
            }
            export.IsEnabled = true;
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("ManagerStatsPage.Load", ex);
            await DisplayAlertAsync("Ошибка", ex.Message, "Ок");
        }
    }

    private static ManagerRow Build(string name, List<Models.Order> orders) => new(
        name, orders.Count, orders.Count(o => o.Status == "new"), orders.Count(o => o.Status == "paid"),
        orders.Count(o => o.Status == "shipped"), orders.Count(o => o.Status == "cancelled"),
        orders.Count(o => o.IsOverdue), orders.Where(o => o.Status is "paid" or "shipped").Sum(o => o.Total));

    private async void Export_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ElectronicStore", "Reports");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"Менеджеры_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.xlsx");
            var lines = new List<object?[]> { new object?[] { "Менеджер", "Всего, шт", "Новых, шт", "Оплачено, шт", "Отправлено, шт", "Отменено, шт", "Просрочено, шт", "Сумма оплаченных и отправленных, ₽" } };
            lines.AddRange(results.Select(r => new object?[] { r.Name, r.Total, r.New, r.Paid, r.Shipped, r.Cancelled, r.Overdue, r.Revenue }));
            ExcelReport.Save(file, lines);
            await DisplayAlertAsync("Отчёт сохранён", file, "Ок");
        }
        catch (Exception ex) { await DisplayAlertAsync("Ошибка", ex.Message, "Ок"); }
    }

    private record ManagerRow(string Name, int Total, int New, int Paid, int Shipped, int Cancelled, int Overdue, decimal Revenue);
}
