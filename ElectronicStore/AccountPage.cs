using System.Net.Mail;
using System.Text.RegularExpressions;
using ElectronicStore.Data;
using ElectronicStore.Services;

namespace ElectronicStore;

public class AccountPage : ContentPage
{
    private readonly Entry email = new() { Keyboard = Keyboard.Email, MaxLength = 120 };
    private readonly Entry phone = new() { Keyboard = Keyboard.Telephone, MaxLength = 20 };
    private readonly Entry oldPassword = new() { IsPassword = true, MaxLength = 100 };
    private readonly Entry password = new() { IsPassword = true, MaxLength = 100 };
    private readonly Entry confirm = new() { IsPassword = true, MaxLength = 100 };
    private readonly Button save = new() { Text = "Сохранить изменения", BackgroundColor = Color.FromArgb("#0F6CBD"), TextColor = Colors.White };

    public AccountPage()
    {
        Title = "Настройки аккаунта";
        var user = AuthService.CurrentUser;
        email.Text = user?.Email;
        phone.Text = user?.Phone;
        save.Clicked += Save_Clicked;
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 10, MaximumWidthRequest = 600,
                Children =
                {
                    new Label { Text = "Настройки аккаунта", FontSize = 24, FontAttributes = FontAttributes.Bold },
                    new Label { Text = "Электронная почта" }, email,
                    new Label { Text = "Телефон с кодом страны (+7...)" }, phone,
                    new Label { Text = "Текущий пароль (для подтверждения)" }, oldPassword,
                    new Label { Text = "Новый пароль (оставьте пустым, если не меняете)" }, password,
                    new Label { Text = "Повторите новый пароль" }, confirm,
                    save
                }
            }
        };
    }

    private async void Save_Clicked(object? sender, EventArgs e)
    {
        if (AuthService.CurrentUser is not { } current) return;
        save.IsEnabled = false;
        try
        {
            using var db = new ShopContext();
            var user = db.Users.SingleOrDefault(u => u.Id == current.Id);
            if (user is null || user.Password != oldPassword.Text)
            {
                await DisplayAlertAsync("Ошибка", "Неверный текущий пароль.", "Ок");
                return;
            }

            var newEmail = email.Text?.Trim() ?? "";
            var inputPhone = phone.Text?.Trim() ?? "";
            var digits = PhoneValidator.OnlyDigits(inputPhone);
            var emailChanged = newEmail != (user.Email ?? "");
            var phoneChanged = inputPhone != (user.Phone ?? "");
            var newPhone = phoneChanged ? "+" + digits : user.Phone;
            var newPassword = password.Text ?? "";
            if (emailChanged && (!MailAddress.TryCreate(newEmail, out var address) || address.Address != newEmail || newEmail.Length > 120))
            {
                await DisplayAlertAsync("Ошибка", "Введите корректную почту.", "Ок");
                return;
            }
            if (phoneChanged && (!Regex.IsMatch(inputPhone, @"^\+[0-9 ()-]+$") || !Regex.IsMatch(digits, @"^[1-9][0-9]{7,14}$")))
            {
                await DisplayAlertAsync("Ошибка", "Введите международный телефон с + и кодом страны.", "Ок");
                return;
            }
            if (newPassword != (confirm.Text ?? "") || (newPassword.Length > 0 && newPassword.Length < 6))
            {
                await DisplayAlertAsync("Ошибка", "Пароли должны совпадать и содержать не менее 6 символов.", "Ок");
                return;
            }

            var normalizedEmail = newEmail.ToLowerInvariant();
            if (emailChanged && (db.Users.Any(u => u.Id != user.Id && u.Email != null && u.Email.ToLower() == normalizedEmail) ||
                db.Customers.Any(c => (c.UserId == null || c.UserId != user.Id) && c.Email.ToLower() == normalizedEmail)))
            {
                await DisplayAlertAsync("Ошибка", "Эта почта уже используется.", "Ок");
                return;
            }

            if (emailChanged) user.Email = newEmail;
            if (phoneChanged) user.Phone = newPhone;
            if (newPassword.Length > 0) user.Password = newPassword;
            foreach (var customer in db.Customers.Where(c => c.UserId == user.Id))
            {
                if (emailChanged) customer.Email = newEmail;
                if (phoneChanged) customer.Phone = newPhone;
            }

            db.SaveChanges();
            AuthService.SignIn(user);
            oldPassword.Text = password.Text = confirm.Text = "";
            await DisplayAlertAsync("Готово", "Данные аккаунта сохранены.", "Ок");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("AccountPage.Save", ex);
            await DisplayAlertAsync("Ошибка сохранения", ex.InnerException?.Message ?? ex.Message, "Ок");
        }
        finally { save.IsEnabled = true; }
    }
}
