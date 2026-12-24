namespace ElectronicStore;

// Оболочка покупательской части: вкладки «Каталог» и «Корзина».
// Открывается после входа под учётной записью с ролью «customer».
public partial class CustomerShell : Shell
{
    public CustomerShell()
    {
        InitializeComponent();
    }
}
