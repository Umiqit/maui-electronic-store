namespace ElectronicStore.Models;

// Пользователь приложения (вход администратора / менеджера / покупателя).
// Пароль хранится в открытом виде — это учебный проект, для продакшена
// нужны хэши (bcrypt/argon2) и нормальная система аутентификации.
public class AppUser
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    // "admin" — полный доступ, "manager" — просмотр/заказы/клиенты,
    // "customer" — покупатель (каталог, корзина, личный кабинет)
    public string Role { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    // Контакты (заполняются при регистрации / создании аккаунта)
    public string? Phone { get; set; }
    public string? Email { get; set; }
}
