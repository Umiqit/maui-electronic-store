using ElectronicStore.Data;
using ElectronicStore.Services;

namespace ElectronicStore;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        CrashLog.Write("LoginPage: конструктор");
        InitializeComponent();
    }

    // Плавное появление карточки входа
    protected override void OnAppearing()
    {
        base.OnAppearing();

        LoginCard.Opacity = 0;
        LoginCard.TranslationY = 20;
        _ = Task.WhenAll(
            LoginCard.FadeToAsync(1, 400, Easing.CubicOut),
            LoginCard.TranslateToAsync(0, 0, 400, Easing.CubicOut));
    }

    private void PasswordEntry_Completed(object? sender, EventArgs e)
    {
        // Enter в поле пароля = нажатие «Войти»
        LoginButton_Clicked(LoginButton, EventArgs.Empty);
    }

    private void RegisterButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        Navigation.PushAsync(new RegistrationPage());
    }

    private async void LoginButton_Clicked(object? sender, EventArgs e)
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

        var login = LoginEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (login.Length == 0 || password.Length == 0)
        {
            SoundService.PlayError();
            await ShowError("Введите логин и пароль");
            return;
        }

        try
        {
            using var context = new ShopContext();
            var user = context.Users
                .FirstOrDefault(u => u.Login == login && u.Password == password);

            if (user is null)
            {
                SoundService.PlayError();
                await ShowError("Неверный логин или пароль");
                return;
            }

            AuthService.SignIn(user);
            SoundService.PlaySuccess();
            CrashLog.Write($"LoginPage: вход выполнен ({user.Login}, {user.Role})");

            // Переход по роли: покупатель — в витрину магазина,
            // администратор/менеджер — в панель управления
            if (Application.Current is not null)
            {
                Application.Current.MainPage = user.Role == "customer"
                    ? new CustomerShell()
                    : new AppShell();
            }
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("LoginPage: вход", ex);
            await DisplayAlertAsync("Ошибка подключения к базе данных",
                $"Проверьте, что PostgreSQL запущен и база shopdb создана.\n\n{ex.Message}", "Ок");
        }
    }

    // Показ ошибки: текст + покачивание карточки
    private async Task ShowError(string text)
    {
        ErrorLabel.Text = text;
        ErrorLabel.IsVisible = true;
        ErrorLabel.Opacity = 0;
        await ErrorLabel.FadeToAsync(1, 150, Easing.CubicOut);

        // Покачивание карточки (последовательно, чтобы анимации не конфликтовали)
        await LoginCard.TranslateToAsync(-8, 0, 50);
        await LoginCard.TranslateToAsync(8, 0, 50);
        await LoginCard.TranslateToAsync(-5, 0, 50);
        await LoginCard.TranslateToAsync(5, 0, 50);
        await LoginCard.TranslateToAsync(0, 0, 50);
    }
}
