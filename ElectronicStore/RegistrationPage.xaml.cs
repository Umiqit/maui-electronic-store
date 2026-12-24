using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

// Регистрация покупателя: создаётся аккаунт (users, роль customer)
// и профиль покупателя (customers), привязанный к аккаунту.
// После регистрации вход выполняется автоматически.
public partial class RegistrationPage : ContentPage
{
    private readonly ShopContext shopContext = new();

    public IReadOnlyList<CountryCode> Countries => PhoneValidator.Countries;

    public RegistrationPage()
    {
        CrashLog.Write("RegistrationPage: конструктор");
        InitializeComponent();
        BindingContext = this;
        CountryPicker.SelectedIndex = 0;
    }

    private void CountryPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (CountryPicker.SelectedItem is CountryCode country)
        {
            PhoneHintLabel.Text = $"Введите {country.Digits} цифр номера без кода страны";
        }
    }

    private void BackButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        Navigation.PopAsync();
    }

    private async void RegisterButton_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        ErrorLabel.IsVisible = false;

        // === Проверки ===
        var fullName = FullNameEntry.Text?.Trim() ?? string.Empty;
        if (!FullNameValidator.IsValid(fullName))
        {
            await Fail("Введите ФИО полностью: Фамилия Имя Отчество кириллицей");
            return;
        }

        var login = LoginEntry.Text?.Trim() ?? string.Empty;
        if (login.Length < 3)
        {
            await Fail("Логин должен содержать минимум 3 символа");
            return;
        }

        var password = PasswordEntry.Text ?? string.Empty;
        if (password.Length < 6)
        {
            await Fail("Пароль должен содержать минимум 6 символов");
            return;
        }

        if (password != (PasswordConfirmEntry.Text ?? string.Empty))
        {
            await Fail("Пароли не совпадают");
            return;
        }

        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            await Fail("Введите корректную электронную почту");
            return;
        }

        if (CountryPicker.SelectedItem is not CountryCode country)
        {
            await Fail("Выберите код страны телефона");
            return;
        }

        if (!PhoneValidator.IsValid(country, PhoneEntry.Text))
        {
            await Fail($"Номер телефона должен содержать ровно {country.Digits} цифр");
            return;
        }

        var phone = PhoneValidator.FullNumber(country, PhoneEntry.Text);

        // Логин и почта должны быть уникальными
        if (shopContext.Users.Any(u => u.Login == login))
        {
            await Fail($"Логин «{login}» уже занят");
            return;
        }

        // Почта занята, только если уже привязана к другому аккаунту
        if (shopContext.Customers.Any(c => c.Email == email && c.UserId != null))
        {
            await Fail($"Почта «{email}» уже зарегистрирована");
            return;
        }

        try
        {
            // Сначала сохраняем аккаунт — только после этого EF присвоит ему Id
            var user = new AppUser
            {
                Login = login,
                Password = password,
                Role = "customer",
                FullName = fullName,
                Phone = phone,
                Email = email
            };
            shopContext.Users.Add(user);
            shopContext.SaveChanges();

            // Теперь user.Id известен — привязываем профиль покупателя к аккаунту.
            // (Раньше UserId ставился до SaveChanges и оказывался 0 —
            //  база отклоняла запись из-за внешнего ключа, регистрация падала.)
            var customer = new Customer
            {
                Name = fullName,
                Email = email,
                Phone = phone,
                UserId = user.Id
            };
            shopContext.Customers.Add(customer);
            shopContext.SaveChanges();

            SoundService.PlaySuccess();
            CrashLog.Write($"RegistrationPage: зарегистрирован {login}");

            // Автоматический вход
            AuthService.SignIn(user);
            if (Application.Current is not null)
            {
                Application.Current.MainPage = new CustomerShell();
            }
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("RegistrationPage.Register", ex);
            await Fail("Ошибка регистрации: " + (ex.InnerException?.Message ?? ex.Message));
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
