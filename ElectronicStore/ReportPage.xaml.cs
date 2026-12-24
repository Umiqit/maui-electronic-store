using System.Globalization;
using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

// Конструктор отчётов: выбор критериев — тип отчёта, категория,
// модель/название, период дат, статус заказа. Предпросмотр количества
// строк и сохранение в Excel (Документы\ElectronicStore\Reports).
public partial class ReportPage : ContentPage
{
    private readonly ShopContext shopContext = new();
    private List<AppUser> managers = new();

    private static readonly (string Value, string Title)[] ReportTypes =
    {
        ("products", "Список товаров"),
        ("sales", "Продажи (позиции заказов)"),
    };

    private static readonly (string Value, string Title)[] Statuses =
    {
        ("", "Все статусы"),
        ("new", "Новый"),
        ("paid", "Оплачен"),
        ("shipped", "Отправлен"),
        ("cancelled", "Отменён"),
    };

    public ReportPage()
    {
        CrashLog.Write("ReportPage: конструктор");
        InitializeComponent();

        ReportTypePicker.ItemsSource = ReportTypes.Select(t => t.Title).ToList();
        ReportTypePicker.SelectedIndex = 0;

        StatusPicker.ItemsSource = Statuses.Select(s => s.Title).ToList();
        StatusPicker.SelectedIndex = 0;

        LoadCategories();
        LoadManagers();
    }

    private void LoadManagers()
    {
        try
        {
            managers = shopContext.Users.Where(u => u.Role == "manager").OrderBy(u => u.FullName).ToList();
            ManagerFilterPicker.ItemsSource = new[] { "Все менеджеры", "Без менеджера" }.Concat(managers.Select(m => $"{m.FullName} ({m.Login})")).ToList();
            ManagerFilterPicker.SelectedIndex = 0;
        }
        catch (Exception ex) { CrashLog.WriteException("ReportPage.LoadManagers", ex); }
    }

    private void LoadCategories()
    {
        try
        {
            var items = new List<string> { "Все категории" };
            items.AddRange(shopContext.Categories
                .OrderBy(c => c.Name)
                .Select(c => c.Name));
            CategoryPicker.ItemsSource = items;
            CategoryPicker.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("ReportPage.LoadCategories", ex);
        }
    }

    private void Close_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        Navigation.PopAsync();
    }

    private string? SelectedCategory =>
        CategoryPicker.SelectedIndex > 0 && CategoryPicker.ItemsSource is List<string> items &&
        CategoryPicker.SelectedIndex < items.Count
            ? items[CategoryPicker.SelectedIndex]
            : null;

    private string? SelectedStatus =>
        StatusPicker.SelectedIndex >= 0 ? Statuses[StatusPicker.SelectedIndex].Value : null;

    private bool IsSalesReport => ReportTypePicker.SelectedIndex == 1;

    // Построение запроса продаж по выбранным критериям
    private IQueryable<Models.OrderItem> BuildSalesQuery()
    {
        var query = shopContext.OrderItems
            .Include(oi => oi.Order).ThenInclude(o => o.Customer)
            .Include(oi => oi.Order).ThenInclude(o => o.Manager)
            .Include(oi => oi.Product).ThenInclude(p => p.Category)
            .AsQueryable();

        if (ManagerFilterPicker.SelectedIndex == 1)
            query = query.Where(oi => oi.Order.ManagerId == null);
        else if (ManagerFilterPicker.SelectedIndex >= 2)
        {
            var managerId = managers[ManagerFilterPicker.SelectedIndex - 2].Id;
            query = query.Where(oi => oi.Order.ManagerId == managerId);
        }

        if (SelectedCategory is not null)
        {
            query = query.Where(oi => oi.Product.Category.Name == SelectedCategory);
        }

        var model = ModelEntry.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(model))
        {
            query = query.Where(oi =>
                EF.Functions.ILike(oi.Product.Name, $"%{model}%"));
        }

        if (TryParseDate(DateFromEntry.Text, out var dateFrom))
        {
            query = query.Where(oi => oi.Order.OrderDate >= dateFrom);
        }
        if (TryParseDate(DateToEntry.Text, out var dateTo))
        {
            query = query.Where(oi => oi.Order.OrderDate < dateTo.AddDays(1));
        }

        if (!string.IsNullOrEmpty(SelectedStatus))
        {
            query = query.Where(oi => oi.Order.Status == SelectedStatus);
        }

        return query;
    }

    // Построение запроса товаров по выбранным критериям
    private IQueryable<Product> BuildProductsQuery()
    {
        var query = shopContext.Products.Include(p => p.Category).AsQueryable();

        if (SelectedCategory is not null)
        {
            query = query.Where(p => p.Category.Name == SelectedCategory);
        }

        var model = ModelEntry.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(model))
        {
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{model}%") ||
                EF.Functions.ILike(p.Description, $"%{model}%"));
        }

        return query;
    }

    private async void Preview_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        try
        {
            int count;
            decimal sum = 0m;
            if (IsSalesReport)
            {
                var rows = BuildSalesQuery().ToList();
                count = rows.Count;
                sum = rows.Sum(r => r.Quantity * r.Price);
            }
            else
            {
                count = BuildProductsQuery().Count();
            }

            PreviewPanel.IsVisible = true;
            PreviewLabel.Text = IsSalesReport
                ? $"В отчёт попадёт позиций: {count} · На сумму: {sum:0.00} ₽"
                : $"В отчёт попадёт товаров: {count}";
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка", ex.Message, "Ок");
        }
    }

    private async void Generate_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        try
        {
            var reportsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ElectronicStore", "Reports");
            Directory.CreateDirectory(reportsDir);

            var stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
            List<object?[]> lines;
            string filePath;

            if (IsSalesReport)
            {
                filePath = Path.Combine(reportsDir, $"Продажи_{stamp}.xlsx");
                lines = new List<object?[]> { new object?[] { "Категория", "№ заказа", "Покупатель", "Менеджер", "Товар", "Количество", "Ед. изм.", "Цена", "Сумма", "Дата заказа", "Статус" } };
                var rows = BuildSalesQuery()
                    .OrderBy(oi => oi.Product.Category.Name)
                    .ThenBy(oi => oi.OrderId)
                    .ToList();
                lines.AddRange(rows.Select(oi => new object?[] { oi.Product?.Category?.Name, oi.OrderId, oi.Order.Customer?.Name, oi.Order.Manager?.FullName, oi.Product?.Name,
                    oi.Quantity, oi.Unit, oi.Price, oi.Quantity * oi.Price, oi.Order.OrderDate, oi.Order.Status }));
            }
            else
            {
                filePath = Path.Combine(reportsDir, $"Товары_{stamp}.xlsx");
                lines = new List<object?[]> { new object?[] { "Категория", "Название", "Описание", "Цена", "Остаток", "Ед. изм." } };
                var rows = BuildProductsQuery().OrderBy(p => p.Name).ToList();
                lines.AddRange(rows.Select(p => new object?[] { p.Category?.Name, p.Name, p.Description, p.Price, p.StockQuantity, p.Unit }));
            }

            ExcelReport.Save(filePath, lines);

            SoundService.PlaySuccess();
            CrashLog.Write($"ReportPage: отчёт сохранён: {filePath}");

            var open = await DisplayAlertAsync("Отчёт готов",
                $"Отчёт сохранён в файл:\n{filePath}\n\nОткрыть папку с отчётами?",
                "Да", "Нет");
            if (open)
            {
                OpenFolder(reportsDir);
            }
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("ReportPage.Generate", ex);
            await DisplayAlertAsync("Ошибка формирования отчёта", ex.Message, "Ок");
        }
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

    private static void OpenFolder(string folder)
    {
        try
        {
#if WINDOWS
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "\"" + folder + "\"",
                UseShellExecute = true
            });
#endif
        }
        catch
        {
            // Не удалось открыть папку — путь уже показан в сообщении
        }
    }
}
