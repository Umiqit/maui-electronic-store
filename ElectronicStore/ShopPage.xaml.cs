using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

// Витрина магазина (от лица покупателя): каталог, поиск, добавление в корзину.
public partial class ShopPage : ContentPage
{
    private readonly ShopContext shopContext = new();
    private int statusVersion;

    public ICommand LogoutCommand { get; private set; }

    public ShopPage()
    {
        CrashLog.Write("ShopPage: конструктор");
        InitializeComponent();

        UserLabel.Text = $"{AuthService.CurrentUser?.FullName} · {AuthService.RoleTitle}";
        LogoutCommand = new Command(execute: Logout);

        CartService.Changed += UpdateCartButton;
        UpdateCartButton();

        this.BindingContext = this;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        CrashLog.Write("ShopPage: OnAppearing");
        LoadCategories();
        ApplyFilter();
    }

    // Лента категорий («Все» + категории из базы), как в ДНС
    private void LoadCategories()
    {
        try
        {
            var names = shopContext.Categories
                .OrderBy(c => c.Name)
                .Select(c => c.Name)
                .ToList();
            names.Insert(0, "Все");

            var chips = names.Select(n => new CategoryChip(n)).ToList();
            chips[0].IsSelected = true;
            CategoryChips = new ObservableCollection<CategoryChip>(chips);
            OnPropertyChanged(nameof(CategoryChips));
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("ShopPage.LoadCategories", ex);
        }
    }

    public ObservableCollection<CategoryChip> CategoryChips { get; private set; } = new();

    private string? selectedCategory;

    // Выбор категории в ленте
    private void CategoryChip_Tapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not CategoryChip chip)
        {
            return;
        }

        SoundService.PlayClick();
        selectedCategory = chip.Name == "Все" ? null : chip.Name;

        foreach (var c in CategoryChips)
        {
            c.IsSelected = c.Name == chip.Name;
        }

        ApplyFilter();
    }

    // Каталог из базы с учётом поиска и выбранной категории
    private void LoadProducts(string? filter = null)
    {
        try
        {
            var query = shopContext.Products.Include(p => p.Category).AsQueryable();
            if (!string.IsNullOrWhiteSpace(filter))
            {
                // Регистронезависимый поиск (как в админке) по названию и описанию
                query = query.Where(p =>
                    EF.Functions.ILike(p.Name, $"%{filter.Trim()}%") ||
                    EF.Functions.ILike(p.Description, $"%{filter.Trim()}%"));
            }
            if (selectedCategory is not null)
            {
                query = query.Where(p => p.Category.Name == selectedCategory);
            }

            collectionView.ItemsSource = new ObservableCollection<Product>(
                query.OrderBy(p => p.Name).ToList());
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("ShopPage.LoadProducts", ex);
            MainThread.BeginInvokeOnMainThread(async () =>
                await DisplayAlertAsync("Ошибка подключения к базе данных", ex.Message, "Ок"));
        }
    }

    private void ApplyFilter()
    {
        LoadProducts(SearchBar.Text);
    }

    private void UpdateCartButton()
    {
        CartButton.Text = $"Корзина ({CartService.TotalCount}) · {CartService.TotalPrice:0.00} ₽";
    }

    private async void AddToCart_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (sender is not Button button || button.CommandParameter is not Product product)
        {
            return;
        }

        if (product.StockQuantity <= 0)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Нет в наличии", "Этого товара нет на складе", "Ок");
            return;
        }

        if (CartService.Add(product))
        {
            SoundService.PlayAdd();
            ShowStatus($"«{product.Name}» — в корзине", Color.FromArgb("#107C10"));
        }
        else
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Корзина",
                $"В наличии только {product.StockInfo} товара «{product.Name}»", "Ок");
        }
    }

    private async void CartButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        await Navigation.PushAsync(new CartPage());
    }

    private void SearchButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        ApplyFilter();
    }

    private void LogoutButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        Logout();
    }

    private void Logout()
    {
        AuthService.Logout();
        CartService.Clear();
        if (Application.Current is not null)
        {
            Application.Current.MainPage = new NavigationPage(new LoginPage());
        }
    }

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

// Категория в ленте фильтров витрины: выбранная подсвечивается синим
public class CategoryChip : BindableObject
{
    public string Name { get; }

    public CategoryChip(string name) => Name = name;

    private bool isSelected;
    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (isSelected == value)
            {
                return;
            }
            isSelected = value;
            OnPropertyChanged(nameof(IsSelected));
            OnPropertyChanged(nameof(BackgroundColor));
            OnPropertyChanged(nameof(TextColor));
            OnPropertyChanged(nameof(FontAttr));
        }
    }

    public Color BackgroundColor => IsSelected ? Color.FromArgb("#0F6CBD") : Colors.White;
    public Color TextColor => IsSelected ? Colors.White : Color.FromArgb("#0F6CBD");
    public FontAttributes FontAttr => IsSelected ? FontAttributes.Bold : FontAttributes.None;
}
