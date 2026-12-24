using System.Collections.ObjectModel;
using ElectronicStore.Data;
using ElectronicStore.Models;
using ElectronicStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ElectronicStore;

// Личный кабинет покупателя: данные аккаунта и история его заказов.
// Заказы ищутся через профиль покупателя (customers.user_id = текущий аккаунт).
public partial class ProfilePage : ContentPage
{
    private readonly ShopContext shopContext = new();

    public ProfilePage()
    {
        CrashLog.Write("ProfilePage: конструктор");
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadProfile();
    }

    private async void Account_Clicked(object? sender, EventArgs e) => await Navigation.PushAsync(new AccountPage());

    private void LoadProfile()
    {
        var user = AuthService.CurrentUser;
        if (user is null)
        {
            return;
        }

        NameLabel.Text = user.FullName;
        AvatarLabel.Text = string.IsNullOrWhiteSpace(user.FullName)
            ? "?"
            : user.FullName.Substring(0, 1).ToUpper();
        ContactsLabel.Text = $"{user.Login} · {user.Email} · {user.Phone}";

        try
        {
            // Профиль покупателя, привязанный к аккаунту, и его заказы с позициями
            var orders = shopContext.Orders.AsNoTracking()
                .Include(o => o.OrderItems).ThenInclude(i => i.Product)
                .Where(o => o.Customer != null && o.Customer.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            StatsLabel.Text = orders.Count == 0
                ? "Заказов пока нет"
                : $"Заказов: {orders.Count} · На сумму: {orders.Sum(o => o.Total):0.00} ₽";

            var rows = orders.Select(o => new ProfileOrderRow(o)).ToList();
            ordersView.ItemsSource = new ObservableCollection<ProfileOrderRow>(rows);
            EmptyLabel.IsVisible = rows.Count == 0;

            // Плавное появление карточки
            UserCard.Opacity = 0;
            UserCard.TranslationY = 16;
            _ = Task.WhenAll(
                UserCard.FadeToAsync(1, 400, Easing.CubicOut),
                UserCard.TranslateToAsync(0, 0, 400, Easing.CubicOut));
        }
        catch (Exception ex)
        {
            SoundService.PlayError();
            CrashLog.WriteException("ProfilePage.LoadProfile", ex);
        }
    }

    private void Logout_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        AuthService.Logout();
        if (Application.Current is not null)
        {
            Application.Current.MainPage = new NavigationPage(new LoginPage());
        }
    }
}

// Строка заказа для отображения в личном кабинете
public class ProfileOrderRow
{
    public int Id { get; }
    public string Header { get; }
    public string ItemsInfo { get; }
    public string TotalInfo { get; }
    public string StatusTitle { get; }
    public Color StatusColor { get; }

    public ProfileOrderRow(Order order)
    {
        Id = order.Id;
        Header = $"Заказ №{order.Id} · {order.OrderDate:dd.MM.yyyy HH:mm}";
        ItemsInfo = string.Join(" · ", order.OrderItems.Select(i => $"{i.Product?.Name} ×{i.QuantityInfo}"));
        TotalInfo = $"Итого: {order.Total:0.00} ₽";
        StatusTitle = order.StatusTitle;
        StatusColor = order.StatusColor;
    }
}
