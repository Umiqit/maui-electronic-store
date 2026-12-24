using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

public partial class HomePage : ContentPage
{
    // Контекст данных (ЛР3) и коллекция для работы с данными (ЛР4)
    private readonly ShopContext shopContext;
    public ObservableCollection<Product> Products { get; set; }

    // Команды интерфейса ICommand (ЛР2, ЛР5)
    public ICommand CancelCommand { get; private set; }
    public ICommand CreateCommand { get; private set; }
    public ICommand EditCommand { get; private set; }
    public ICommand SaveCommand { get; private set; }
    public ICommand FindCommand { get; private set; }
    public ICommand DeleteCommand { get; private set; }
    public ICommand ProductsReportCommand { get; private set; }
    public ICommand SalesReportCommand { get; private set; }
    public ICommand CategoryReportCommand { get; private set; }
    public ICommand ReportBuilderCommand { get; private set; }
    public ICommand OrdersCommand { get; private set; }
    public ICommand AddCustomerCommand { get; private set; }
    public ICommand AddCategoryCommand { get; private set; }
    public ICommand AddUserCommand { get; private set; }
    public ICommand LogoutCommand { get; private set; }
    public ICommand AccountCommand { get; private set; }
    public ICommand ManagerStatsCommand { get; private set; }

    // Счётчик версий для статус-баннера (чтобы анимации не перекрывались)
    private int statusVersion;

    public HomePage()
    {
        CrashLog.Write("HomePage: конструктор, начало");
        InitializeComponent();

        shopContext = new ShopContext();
        Products = new ObservableCollection<Product>();
        CrashLog.Write("HomePage: конструктор, контекст создан");

        // Подпись текущего пользователя и его роли
        RoleLabel.Text = $"{AuthService.CurrentUser?.FullName} · {AuthService.RoleTitle}";

        // Отмена: возвращает список к данным из базы (ЛР5)
        CancelCommand = new Command(execute: () =>
        {
            SoundService.PlayClick();
            LoadProducts();
        });

        // Создать: переход на страницу добавления товара (ЛР5)
        CreateCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            await Navigation.PushAsync(new AddProductPage());
        });

        // Редактировать: переход на страницу редактирования выбранного товара (ЛР5).
        // Доступно только администратору.
        EditCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            if (!AuthService.IsAdmin)
            {
                SoundService.PlayError();
                ShowStatus("Редактирование доступно только администратору", Color.FromArgb("#C42B1C"));
                return;
            }

            if (collectionView.SelectedItem is Product product)
            {
                await Navigation.PushAsync(new EditProductPage(product));
            }
            else
            {
                SoundService.PlayError();
                await DisplayAlertAsync("Редактировать", "Выберите товар в списке", "Ок");
            }
        });

        // Сохранить: фиксирует изменения в базе данных (ЛР5)
        SaveCommand = new Command(execute: SaveHandler);

        // Найти: фокус на панели поиска (ЛР7)
        FindCommand = new Command(execute: () =>
        {
            SoundService.PlayClick();
            SearchName.Focus();
        });

        // Удалить: помечает выбранный товар к удалению (ЛР5).
        // Доступно только администратору.
        DeleteCommand = new Command(execute: DeleteHandler);

        // Отчёты: сохранение в Excel-файлы в Документах\ElectronicStore\Reports
        ProductsReportCommand = new Command(execute: () => GenerateReport(products: true));
        SalesReportCommand = new Command(execute: () => GenerateReport(products: false));
        CategoryReportCommand = new Command(execute: () => GenerateCategoryReport());

        // Конструктор отчётов: выбор критериев (категория, даты, модель, статус)
        ReportBuilderCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            await Navigation.PushAsync(new ReportPage());
        });

        // Просмотр заказов (доступно администратору и менеджеру)
        OrdersCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            await Navigation.PushAsync(new OrdersPage());
        });

        AddCustomerCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            await Navigation.PushAsync(new AddCustomerPage());
        });

        // Добавление категории (администратор и менеджер)
        AddCategoryCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            await Navigation.PushAsync(new AddCategoryPage());
        });

        // Создание аккаунтов менеджеров и покупателей — только администратор
        AddUserCommand = new Command(execute: async () =>
        {
            SoundService.PlayClick();
            if (!AuthService.IsAdmin)
            {
                SoundService.PlayError();
                ShowStatus("Создание пользователей доступно только администратору", Color.FromArgb("#C42B1C"));
                return;
            }
            await Navigation.PushAsync(new AddUserPage());
        });

        // Выход из аккаунта: возврат на страницу входа
        LogoutCommand = new Command(execute: () =>
        {
            SoundService.PlayClick();
            AuthService.Logout();
            if (Application.Current is not null)
            {
                Application.Current.MainPage = new NavigationPage(new LoginPage());
            }
        });

        AccountCommand = new Command(async () => await Navigation.PushAsync(new AccountPage()));
        ManagerStatsCommand = new Command(async () => await Navigation.PushAsync(new ManagerStatsPage()));
        this.BindingContext = this;
    }

    // Загрузка данных при появлении страницы (ЛР4) + анимация появления
    protected override void OnAppearing()
    {
        base.OnAppearing();
        CrashLog.Write("HomePage: OnAppearing");

        collectionView.Opacity = 0;
        collectionView.TranslationY = 24;
        SearchPanel.Opacity = 0;
        SearchPanel.TranslationY = 16;

        CrashLog.Write("HomePage: загрузка товаров из БД");
        LoadProducts();
        CrashLog.Write("HomePage: загрузка завершена");

        _ = Task.WhenAll(
            collectionView.FadeToAsync(1, 400, Easing.CubicOut),
            collectionView.TranslateToAsync(0, 0, 400, Easing.CubicOut),
            SearchPanel.FadeToAsync(1, 400, Easing.CubicOut),
            SearchPanel.TranslateToAsync(0, 0, 400, Easing.CubicOut));
    }

    private void LoadProducts()
    {
        try
        {
            shopContext.ChangeTracker.Clear();
            var products = shopContext.Products
                .Include(p => p.Category)
                .ToList();
            Products = new ObservableCollection<Product>(products);
            this.collectionView.ItemsSource = Products;
            LoadStats();
            LoadCategoryPicker();
        }
        catch (Exception ex)
        {
            // Если PostgreSQL не запущен или база shopdb не создана —
            // показываем сообщение вместо падения приложения.
            SoundService.PlayError();
            MainThread.BeginInvokeOnMainThread(async () =>
                await DisplayAlertAsync("Ошибка подключения к базе данных",
                    $"Проверьте, что PostgreSQL запущен, база shopdb создана скриптом shopdb_postgres.sql, а строка подключения в ShopContext.cs верна.\n\n{ex.Message}",
                    "Ок"));
        }
    }

    // Статистика на главной странице: товары, заказы, покупатели, просроченные заказы
    private void LoadStats()
    {
        try
        {
            StatProducts.Text = shopContext.Products.Count().ToString();
            StatOrders.Text = shopContext.Orders.Count().ToString();
            StatCustomers.Text = shopContext.Customers.Count().ToString();

            var overdue = shopContext.Orders
                .Include(o => o.OrderItems)
                .ToList()
                .Count(o => o.IsOverdue);
            StatOverdue.Text = overdue.ToString();
            StatOverdue.TextColor = overdue > 0
                ? Color.FromArgb("#C42B1C")
                : Color.FromArgb("#107C10");
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("HomePage.LoadStats", ex);
        }
    }

    // Заполнение пикера категорий (первый пункт — «Все категории»)
    private void LoadCategoryPicker()
    {
        try
        {
            var current = CategoryPicker.SelectedIndex;
            var items = new List<string> { "Все категории" };
            items.AddRange(shopContext.Categories
                .OrderBy(c => c.Name)
                .Select(c => c.Name));
            CategoryPicker.ItemsSource = items;
            CategoryPicker.SelectedIndex = current >= 0 && current < items.Count ? current : 0;
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("HomePage.LoadCategoryPicker", ex);
        }
    }

    // Показ баннера статуса с анимацией (всплывает и растворяется)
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
            return; // Успело появиться новое сообщение — не гасим его
        }

        await Task.WhenAll(
            StatusLabel.FadeToAsync(0, 300, Easing.CubicIn),
            StatusLabel.TranslateToAsync(0, -6, 300, Easing.CubicIn));
    }

    // === Отчёты ===
    // Формирование отчёта Excel с шириной столбцов по содержимому.
    // Папка: Документы\ElectronicStore\Reports
    private async void GenerateReport(bool products)
    {
        SoundService.PlayClick();
        try
        {
            var reportsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ElectronicStore", "Reports");
            Directory.CreateDirectory(reportsDir);

            var stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
            string filePath;
            List<object?[]> lines;

            if (products)
            {
                filePath = Path.Combine(reportsDir, $"Товары_{stamp}.xlsx");
                lines = new List<object?[]> { new object?[] { "Название", "Описание", "Цена", "Остаток", "Ед. изм.", "Категория" } };
                var rows = shopContext.Products
                    .Include(p => p.Category)
                    .OrderBy(p => p.Name)
                    .ToList();
                lines.AddRange(rows.Select(p => new object?[] { p.Name, p.Description, p.Price, p.StockQuantity, p.Unit, p.Category?.Name }));
            }
            else
            {
                filePath = Path.Combine(reportsDir, $"Продажи_{stamp}.xlsx");
                lines = new List<object?[]> { new object?[] { "№ заказа", "Покупатель", "Менеджер", "Товар", "Количество", "Ед. изм.", "Цена", "Сумма", "Дата заказа", "Статус" } };
                var rows = shopContext.OrderItems
                    .Include(oi => oi.Order).ThenInclude(o => o.Customer)
                    .Include(oi => oi.Order).ThenInclude(o => o.Manager)
                    .Include(oi => oi.Product)
                    .OrderBy(oi => oi.OrderId)
                    .ToList();
                lines.AddRange(rows.Select(oi => new object?[] { oi.OrderId, oi.Order.Customer?.Name, oi.Order.Manager?.FullName, oi.Product?.Name,
                    oi.Quantity, oi.Unit, oi.Price, oi.Quantity * oi.Price, oi.Order.OrderDate, oi.Order.Status }));
            }

            ExcelReport.Save(filePath, lines);

            SoundService.PlaySuccess();
            CrashLog.Write($"Отчёт сохранён: {filePath}");
            ShowStatus($"Отчёт сохранён: {filePath}", Color.FromArgb("#107C10"));

            var open = await DisplayAlertAsync("Отчёт",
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
            CrashLog.WriteException("GenerateReport", ex);
            await DisplayAlertAsync("Ошибка формирования отчёта", ex.Message, "Ок");
        }
    }

    // Отчёт «Заказы по категориям»: сначала выбор категории (или всех),
    // затем сохранение Excel с позициями заказов выбранной категории
    private async void GenerateCategoryReport()
    {
        SoundService.PlayClick();
        try
        {
            var categories = shopContext.Categories.OrderBy(c => c.Name).ToList();
            var buttons = categories.Select(c => c.Name).ToList();
            buttons.Add("Все категории");
            buttons.Add("Отмена");

            var choice = await DisplayActionSheetAsync(
                "Отчёт по продажам: выберите категорию", "Отмена", null,
                buttons.ToArray());

            if (choice is null || choice == "Отмена")
            {
                return;
            }

            var reportsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ElectronicStore", "Reports");
            Directory.CreateDirectory(reportsDir);

            var stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
            var fileName = choice == "Все категории"
                ? $"Продажи_по_категориям_{stamp}.xlsx"
                : $"Продажи_{choice}_{stamp}.xlsx";
            var filePath = Path.Combine(reportsDir, fileName);

            var query = shopContext.OrderItems
                .Include(oi => oi.Order).ThenInclude(o => o.Customer)
                    .Include(oi => oi.Order).ThenInclude(o => o.Manager)
                .Include(oi => oi.Product).ThenInclude(p => p.Category)
                .AsQueryable();

            if (choice != "Все категории")
            {
                query = query.Where(oi => oi.Product.Category.Name == choice);
            }

            var lines = new List<object?[]> { new object?[] { "Категория", "№ заказа", "Покупатель", "Менеджер", "Товар", "Количество", "Ед. изм.", "Цена", "Сумма", "Дата заказа", "Статус" } };
            lines.AddRange(query
                .OrderBy(oi => oi.Product.Category.Name)
                .ThenBy(oi => oi.OrderId)
                .ToList()
                .Select(oi => new object?[] { oi.Product?.Category?.Name, oi.OrderId, oi.Order.Customer?.Name, oi.Order.Manager?.FullName, oi.Product?.Name,
                    oi.Quantity, oi.Unit, oi.Price, oi.Quantity * oi.Price, oi.Order.OrderDate, oi.Order.Status }));

            ExcelReport.Save(filePath, lines);

            SoundService.PlaySuccess();
            CrashLog.Write($"Отчёт сохранён: {filePath}");
            ShowStatus($"Отчёт сохранён: {filePath}", Color.FromArgb("#107C10"));

            var open = await DisplayAlertAsync("Отчёт",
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
            CrashLog.WriteException("GenerateCategoryReport", ex);
            await DisplayAlertAsync("Ошибка формирования отчёта", ex.Message, "Ок");
        }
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

    private async void SaveHandler(object sender)
    {
        SoundService.PlayClick();
        try
        {
            this.shopContext.SaveChanges();
            SoundService.PlaySuccess();
            ShowStatus("Изменения сохранены", Color.FromArgb("#107C10"));
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка", ex.Message, "Ок");
        }
    }

    private void DeleteHandler(object sender)
    {
        SoundService.PlayClick();

        // Удаление доступно только администратору
        if (!AuthService.IsAdmin)
        {
            SoundService.PlayError();
            ShowStatus("Удаление доступно только администратору", Color.FromArgb("#C42B1C"));
            return;
        }

        if (this.collectionView.SelectedItem is Product product)
        {
            this.shopContext.Products.Remove(product);
            this.Products.Remove(product);
            SoundService.PlaySuccess();
            ShowStatus($"Товар «{product.Name}» удалён", Color.FromArgb("#C42B1C"));
        }
        else
        {
            SoundService.PlayError();
            _ = DisplayAlertAsync("Удалить", "Выберите товар в списке", "Ок");
        }
    }

    // Поиск и фильтры (ЛР7 + улучшения):
    // — регистронезависимый поиск (ILike) по названию и описанию;
    // — фильтр по категории (выбор из списка или поиск по части названия);
    // — диапазон цен (от/до);
    // — только товары в наличии.
    private async void SearchButton_Clicked(object? sender, EventArgs e)
    {
        // Анимация и звук нажатия кнопки
        if (sender is Button button)
        {
            SoundService.PlayClick();
            await button.ScaleToAsync(0.96, 60);
            await button.ScaleToAsync(1.0, 60);
        }
        else
        {
            SoundService.PlayClick();
        }

        string? name = string.IsNullOrWhiteSpace(SearchName.Text) ? null : SearchName.Text.Trim();
        string? category = string.IsNullOrWhiteSpace(SearchCategory.Text) ? null : SearchCategory.Text.Trim();
        var categoryIndex = CategoryPicker.SelectedIndex;
        decimal? priceMin = decimal.TryParse(PriceMinEntry.Text, out var min) ? min : null;
        decimal? priceMax = decimal.TryParse(PriceMaxEntry.Text, out var max) ? max : null;
        var inStockOnly = InStockCheck.IsChecked;

        if (name is null && category is null && categoryIndex <= 0 &&
            priceMin is null && priceMax is null && inStockOnly == false)
        {
            SoundService.PlayError();
            LoadProducts();
            await DisplayAlertAsync("Ошибка", "Данные не были введены", "Ок");
            return;
        }

        var query = shopContext.Products.Include(p => p.Category).AsQueryable();

        if (name is not null)
        {
            // ILike — регистронезависимый LIKE в PostgreSQL: ищет по названию и описанию
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{name}%") ||
                EF.Functions.ILike(p.Description, $"%{name}%"));
        }

        if (category is not null)
        {
            query = query.Where(p => EF.Functions.ILike(p.Category.Name, $"%{category}%"));
        }

        // Выбранная в пикере категория (индекс 0 — «Все категории»)
        if (categoryIndex > 0 && CategoryPicker.ItemsSource is List<string> items &&
            categoryIndex < items.Count)
        {
            var categoryName = items[categoryIndex];
            query = query.Where(p => p.Category.Name == categoryName);
        }

        if (priceMin is not null)
        {
            query = query.Where(p => p.Price >= priceMin);
        }

        if (priceMax is not null)
        {
            query = query.Where(p => p.Price <= priceMax);
        }

        if (inStockOnly)
        {
            query = query.Where(p => p.StockQuantity > 0);
        }

        try
        {
            var found = query.OrderBy(p => p.Name).ToList();
            this.collectionView.ItemsSource = new ObservableCollection<Product>(found);
            ShowStatus($"Найдено товаров: {found.Count}", Color.FromArgb("#0F6CBD"));
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка подключения к базе данных", ex.Message, "Ок");
        }
    }

    // Сброс всех фильтров — возврат полного списка
    private void ResetButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        SearchName.Text = string.Empty;
        SearchCategory.Text = string.Empty;
        CategoryPicker.SelectedIndex = 0;
        PriceMinEntry.Text = string.Empty;
        PriceMaxEntry.Text = string.Empty;
        InStockCheck.IsChecked = true;
        LoadProducts();
        ShowStatus("Фильтры сброшены", Color.FromArgb("#0F6CBD"));
    }
}
