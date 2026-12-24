using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

// Оформление заказа: данные покупателя с полными проверками и сохранение заказа в базу.
public partial class CheckoutPage : ContentPage
{
    // Список стран СНГ для выбора кода телефона (используется в XAML через Binding)
    public IReadOnlyList<CountryCode> Countries => PhoneValidator.Countries;

    public CheckoutPage()
    {
        CrashLog.Write("CheckoutPage: конструктор");
        InitializeComponent();
        this.BindingContext = this;

        CountryPicker.SelectedIndex = 0;
        UpdatePhoneHint();
        SummaryLabel.Text =
            $"В корзине: {CartService.TotalCount} ед. на сумму {CartService.TotalPrice:0.00} ₽";

        // Подставляем данные аккаунта: зарегистрированному пользователю
        // не нужно вводить ФИО, почту и телефон заново
        PrefillFromProfile();
    }

    // Автозаполнение из профиля текущего пользователя
    private void PrefillFromProfile()
    {
        try
        {
            var user = AuthService.CurrentUser;
            if (user is null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(user.FullName))
            {
                FullNameEntry.Text = user.FullName;
            }

            // У старых аккаунтов контакты могут быть не заполнены —
            // берём их из привязанного профиля покупателя
            string? email = user.Email;
            string? phone = user.Phone;
            if ((string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone)) &&
                user.Id > 0)
            {
                using var probe = new ShopContext();
                var profile = probe.Customers.FirstOrDefault(c => c.UserId == user.Id);
                if (profile is not null)
                {
                    email ??= profile.Email;
                    phone ??= profile.Phone;
                }
            }

            if (!string.IsNullOrWhiteSpace(email))
            {
                EmailEntry.Text = email;
            }

            // Телефон вида «+79101234567»: подбираем страну по коду
            // и оставляем в поле только цифры номера
            var storedDigits = PhoneValidator.OnlyDigits(phone);
            if (storedDigits.Length >= 8)
            {
                var bestIndex = -1;
                var bestDigits = string.Empty;
                for (var i = 0; i < Countries.Count; i++)
                {
                    var c = Countries[i];
                    if (storedDigits.StartsWith(c.Code) &&
                        storedDigits.Length - c.Code.Length == c.Digits &&
                        c.Code.Length > (bestIndex >= 0 ? Countries[bestIndex].Code.Length : 0))
                    {
                        bestIndex = i;
                        bestDigits = storedDigits.Substring(c.Code.Length);
                    }
                }

                if (bestIndex >= 0)
                {
                    CountryPicker.SelectedIndex = bestIndex;
                    PhoneEntry.Text = bestDigits;
                }
            }
        }
        catch (Exception ex)
        {
            CrashLog.WriteException("CheckoutPage.PrefillFromProfile", ex);
            // Предзаполнение — необязательный шаг, ошибки игнорируем
        }
    }

    private void UpdatePhoneHint()
    {
        if (CountryPicker.SelectedItem is CountryCode country)
        {
            PhoneHintLabel.Text =
                $"Формат: +{country.Code}, далее {country.Digits} цифр. " +
                $"Пример: {PhoneValidator.Format(country, new string('9', country.Digits))}";
        }
    }

    private void CountryPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        UpdatePhoneHint();
    }

    private async void ConfirmButton_Clicked(object? sender, EventArgs e)
    {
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

        // === Проверки ===

        // 1. ФИО: три слова кириллицей, с заглавных букв, допускается дефис
        var fullName = FullNameEntry.Text?.Trim() ?? string.Empty;
        if (!FullNameValidator.IsValid(fullName))
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Проверьте ФИО",
                "Введите ФИО полностью: «Фамилия Имя Отчество».\n" +
                "Только буквы кириллицы, каждое слово с заглавной буквы. " +
                "Двойные фамилии/имена через дефис допускаются.", "Ок");
            return;
        }

        // 2. Электронная почта
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Проверьте почту",
                "Введите корректный адрес электронной почты, например ivanov@example.com", "Ок");
            return;
        }

        // 3. Телефон: код страны СНГ + точное количество цифр
        if (CountryPicker.SelectedItem is not CountryCode country)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Проверьте телефон", "Выберите страну (код телефона)", "Ок");
            return;
        }

        var digits = PhoneValidator.OnlyDigits(PhoneEntry.Text);
        if (digits.Length != country.Digits)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Проверьте телефон",
                $"Для «{country.Name}» нужно {country.Digits} цифр, введено {digits.Length}.\n" +
                $"Пример: {PhoneValidator.Format(country, new string('9', country.Digits))}", "Ок");
            return;
        }

        // 4. Корзина не пуста
        if (CartService.TotalCount == 0)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Корзина", "Добавьте товары в корзину", "Ок");
            return;
        }

        // === Сохранение заказа ===
        try
        {
            var phone = PhoneValidator.FullNumber(country, PhoneEntry.Text);

            using var context = new ShopContext();

            // Покупатель: сначала ищем профиль, привязанный к аккаунту,
            // затем — по почте; если не нашли — создаём и привязываем к аккаунту
            var userId = AuthService.CurrentUser?.Id;
            var customer = userId is not null
                ? context.Customers.FirstOrDefault(c => c.UserId == userId)
                : null;

            if (customer is null)
            {
                customer = context.Customers.FirstOrDefault(c => c.Email == email && c.UserId == null);
            }

            if (customer is null)
            {
                customer = new Customer
                {
                    Name = fullName,
                    Email = email,
                    Phone = phone,
                    UserId = userId
                };
                context.Customers.Add(customer);
            }
            else
            {
                // Профиль есть — обновляем контакты (пользователь мог их изменить)
                customer.Name = fullName;
                customer.Email = email;
                customer.Phone = phone;
                // Привязываем к аккаунту, если профиль ещё ни к кому не привязан
                if (customer.UserId is null && userId is not null)
                {
                    customer.UserId = userId;
                }
            }

            var order = new Order
            {
                Customer = customer,
                // В PostgreSQL колонка order_date — timestamp without time zone:
                // Npgsql принимает только DateTime с Kind=Unspecified,
                // поэтому DateTime.Now (Local) предварительно нормализуем.
                OrderDate = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                Status = "new"
            };

            foreach (var item in CartService.Items)
            {
                // Перечитываем товар в этом контексте, чтобы списать остаток
                var product = context.Products.Find(item.Product.Id);
                if (product is null || product.StockQuantity < item.Quantity)
                {
                    SoundService.PlayError();
                    await DisplayAlertAsync("Остаток изменился",
                        $"Товара «{item.Product.Name}» недостаточно на складе. " +
                        "Уменьшите количество в корзине.", "Ок");
                    return;
                }

                product.StockQuantity -= item.Quantity;
                order.OrderItems.Add(new OrderItem
                {
                    Product = product,
                    Quantity = item.Quantity,
                    Unit = product.Unit,
                    Price = product.Price
                });
            }

            context.Orders.Add(order);
            context.SaveChanges();

            CartService.Clear();
            SoundService.PlaySuccess();
            CrashLog.Write($"CheckoutPage: заказ №{order.Id} оформлен");

            await DisplayAlertAsync("Заказ оформлен",
                $"Спасибо, {fullName}!\nВаш заказ №{order.Id} на сумму " +
                $"{order.OrderItems.Sum(i => i.Quantity * i.Price):0.00} ₽ принят.\n" +
                "Мы свяжемся с вами по указанному телефону.", "Ок");

            // Возврат в каталог (корень навигации вкладки)
            await Navigation.PopToRootAsync();
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("CheckoutPage.Confirm", ex);
            // Показываем внутреннее исключение — в нём настоящая причина сбоя
            var details = ex.InnerException?.Message ?? ex.Message;
            await DisplayAlertAsync("Ошибка оформления заказа", details, "Ок");
        }
    }
}
