using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;

namespace ElectronicStore;

public partial class AddProductPage : ContentPage
{
    private readonly ShopContext context;

    public AddProductPage()
    {
        InitializeComponent();
        context = new ShopContext();
        UnitPicker.ItemsSource = new[] { "шт.", "компл.", "упак.", "пара" };
        UnitPicker.SelectedIndex = 0;

        // Категории для выбора загружаются из базы данных
        try
        {
            CategoryPicker.ItemsSource = context.Categories.ToList();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            _ = DisplayAlertAsync("Ошибка подключения к базе данных",
                $"Не удалось загрузить категории.\n\n{ex.Message}", "Ок");
        }
    }

    private async void AddProductButton_Clicked(object? sender, EventArgs e)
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

        if (string.IsNullOrWhiteSpace(NameEntry.Text) ||
            !decimal.TryParse(PriceEntry.Text, out var price) ||
            !int.TryParse(StockEntry.Text, out var stock) || stock < 0 || price < 0 ||
            CategoryPicker.SelectedItem is not Category category)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка", "Заполните все поля корректно", "Ок");
            return;
        }

        SoundService.PlayAdd(); // сигнал «добавление товара»

        context.Products.Add(new Product
        {
            Name = NameEntry.Text.Trim(),
            Description = DescriptionEntry.Text,
            Price = price,
            StockQuantity = stock,
            Unit = UnitPicker.SelectedItem as string ?? "шт.",
            CategoryId = category.Id
        });

        try
        {
            context.SaveChanges();
            SoundService.PlaySuccess(); // товар успешно добавлен
            await DisplayAlertAsync("Добавить", "Товар добавлен в базу данных", "Ок");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка", ex.Message, "Ок");
        }
    }
}
