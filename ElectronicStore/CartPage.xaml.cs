using ElectronicStore.Models;
using ElectronicStore.Services;

namespace ElectronicStore;

// Корзина покупателя: изменение количества, удаление позиций, переход к оформлению.
public partial class CartPage : ContentPage
{
    public CartPage()
    {
        CrashLog.Write("CartPage: конструктор");
        InitializeComponent();

        collectionView.ItemsSource = CartService.Items;
        CartService.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        TotalLabel.Text = $"Итого: {CartService.TotalCount} шт. · {CartService.TotalPrice:0.00} ₽";
        CheckoutButton.IsEnabled = CartService.TotalCount > 0;
    }

    private void Plus_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button { CommandParameter: CartItem item })
        {
            if (item.Quantity >= item.Product.StockQuantity)
            {
                SoundService.PlayError();
                DisplayAlertAsync("Остаток", $"В наличии только {item.Product.StockInfo}", "Ок");
                return;
            }
            CartService.SetQuantity(item, item.Quantity + 1);
        }
    }

    private void Minus_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button { CommandParameter: CartItem item })
        {
            CartService.SetQuantity(item, item.Quantity - 1);
        }
    }

    private void Remove_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button { CommandParameter: CartItem item })
        {
            CartService.Remove(item);
        }
    }

    private async void Clear_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (CartService.TotalCount == 0)
        {
            return;
        }

        var confirm = await DisplayAlertAsync("Корзина",
            "Удалить все товары из корзины?", "Да", "Нет");
        if (confirm)
        {
            CartService.Clear();
        }
    }

    private async void Checkout_Clicked(object? sender, EventArgs e)
    {
        SoundService.PlayClick();
        if (CartService.TotalCount == 0)
        {
            SoundService.PlayError();
            await DisplayAlertAsync("Корзина", "Добавьте товары в корзину", "Ок");
            return;
        }

        await Navigation.PushAsync(new CheckoutPage());
    }
}
