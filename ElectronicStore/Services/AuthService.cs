using ElectronicStore.Models;

namespace ElectronicStore.Services;

// Текущий авторизованный пользователь приложения.
// Устанавливается на LoginPage после успешной проверки логина/пароля,
// сбрасывается при выходе из аккаунта.
public static class AuthService
{
    public static AppUser? CurrentUser { get; private set; }

    public static bool IsAuthenticated => CurrentUser is not null;

    public static bool IsAdmin => CurrentUser?.Role == "admin";

    public static string RoleTitle => CurrentUser?.Role switch
    {
        "admin" => "Администратор",
        "manager" => "Менеджер",
        "customer" => "Покупатель",
        _ => "Гость"
    };

    public static void SignIn(AppUser user) => CurrentUser = user;

    public static void Logout() => CurrentUser = null;
}
