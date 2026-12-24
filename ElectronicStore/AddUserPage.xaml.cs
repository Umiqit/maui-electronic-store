using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;

namespace ElectronicStore;

// Создание аккаунта менеджера или покупателя — только для администратора.
// Для роли «покупатель» дополнительно создаётся профиль в таблице customers,
// привязанный к аккаунту (для личного кабинета).
public partial class AddUserPage : ContentPage
{
    private readonly ShopContext shopContext = new();

    public IReadOnlyList<CountryCode> Countries => PhoneValidator.Countries;

    // Роли, которые админ может выдать (свою роль admin создавать не нужно)
    private static readonly (string Value, string Title)[] Roles =
    {
        ("manager", "Менеджер"),
        ("customer", "Покупатель"),
    };

    public AddUserPage()
    {
        CrashLog.Write("AddUserPage: конструктор");
        InitializeComponent();
        BindingContext = this;

        RolePicker.ItemsSource = Roles.Select(r => r.Title).ToList();
        RolePicker.SelectedIndex = 0;
        CountryPicker.SelectedIndex = 0;
    }

    private void CountryPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (CountryPicker.SelectedItem is CountryCode country)
        {
            PhoneHintLabel.Text = $"Введите {country.Digits} цифр номера без кода страны";
        }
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

        // Страница доступна только администратору — страховка на случай
        // прямого перехода по маршруту
        if (!AuthService.IsAdmin)
        {
            await Fail("Создание пользователей доступно только администратору");
            Navigation.RemovePage(this);
            return;
        }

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

        if (RolePicker.SelectedIndex < 0)
        {
            await Fail("Выберите роль");
            return;
        }

        var role = Roles[RolePicker.SelectedIndex].Value;
        var phone = PhoneValidator.FullNumber(country, PhoneEntry.Text);

        if (shopContext.Users.Any(u => u.Login == login))
        {
            await Fail($"Логин «{login}» уже занят");
            return;
        }

        if (role == "customer" && shopContext.Customers.Any(c => c.Email == email))
        {
            await Fail($"Почта «{email}» уже зарегистрирована");
            return;
        }

        try
        {
            var user = new AppUser
            {
                Login = login,
                Password = password,
                Role = role,
                FullName = fullName,
                Phone = phone,
                Email = email
            };
            shopContext.Users.Add(user);

            // Покупателю нужен профиль для заказов и личного кабинета
            Customer? customer = null;
            if (role == "customer")
            {
                customer = new Customer
                {
                    Name = fullName,
                    Email = email,
                    Phone = phone
                };
                shopContext.Customers.Add(customer);
            }

            shopContext.SaveChanges();
            if (customer is not null)
            {
                customer.UserId = user.Id;
                shopContext.SaveChanges();
            }

            SoundService.PlaySuccess();
            CrashLog.Write($"AddUserPage: создан аккаунт {login} ({role})");
            await DisplayAlertAsync("Пользователь создан",
                $"Аккаунт «{login}» с ролью «{Roles[RolePicker.SelectedIndex].Title}» успешно создан.",
                "Ок");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("AddUserPage.Create", ex);
            await Fail("Ошибка создания: " + (ex.InnerException?.Message ?? ex.Message));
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
