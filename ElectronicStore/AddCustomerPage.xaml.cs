using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;

namespace ElectronicStore;

public partial class AddCustomerPage : ContentPage
{
    private readonly ShopContext context;

    public AddCustomerPage()
    {
        InitializeComponent();
        context = new ShopContext();
    }

    private async void AddCustomerButton_Clicked(object? sender, EventArgs e)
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
            string.IsNullOrWhiteSpace(EmailEntry.Text))
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка", "Заполните все поля корректно", "Ок");
            return;
        }

        SoundService.PlayAdd(); // сигнал «добавление покупателя»

        context.Customers.Add(new Customer
        {
            Name = NameEntry.Text.Trim(),
            Email = EmailEntry.Text.Trim(),
            Phone = PhoneEntry.Text
        });

        try
        {
            context.SaveChanges();
            SoundService.PlaySuccess(); // покупатель успешно добавлен
            await DisplayAlertAsync("Добавить", "Покупатель добавлен в базу данных", "Ок");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Ошибка", ex.Message, "Ок");
        }
    }
}
