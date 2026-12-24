using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;

namespace ElectronicStore;

// Добавление новой категории товаров (доступно администратору и менеджеру)
public partial class AddCategoryPage : ContentPage
{
    private readonly ShopContext shopContext = new();

    public AddCategoryPage()
    {
        CrashLog.Write("AddCategoryPage: конструктор");
        InitializeComponent();
    }

    private void CancelButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        Navigation.PopAsync();
    }

    private async void CreateButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        ErrorLabel.IsVisible = false;

        var name = NameEntry.Text?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            await Fail("Введите название категории");
            return;
        }

        // Регистронезависимая проверка на дубликат
        if (shopContext.Categories.Any(c => c.Name.ToLower() == name.ToLower()))
        {
            await Fail($"Категория «{name}» уже существует");
            return;
        }

        try
        {
            shopContext.Categories.Add(new Category { Name = name });
            shopContext.SaveChanges();

            SoundService.PlaySuccess();
            CrashLog.Write($"AddCategoryPage: добавлена категория «{name}»");
            await DisplayAlertAsync("Категория", $"Категория «{name}» добавлена.", "Ок");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("AddCategoryPage.Create", ex);
            await Fail("Ошибка: " + (ex.InnerException?.Message ?? ex.Message));
        }

        async Task Fail(string message)
        {
            SoundService.PlayError();
            ErrorLabel.Text = message;
            ErrorLabel.IsVisible = true;
            await ErrorLabel.TranslateToAsync(-8, 0, 50);
            await ErrorLabel.TranslateToAsync(8, 0, 50);
            await ErrorLabel.TranslateToAsync(-5, 0, 50);
            await ErrorLabel.TranslateToAsync(0, 0, 50);
        }
    }
}
