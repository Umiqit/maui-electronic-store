namespace ElectronicStore.Models;

// Покупатель (таблица customers)
public partial class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }

    // Аккаунт приложения, к которому привязан профиль покупателя (регистрация)
    public int? UserId { get; set; }

    public virtual AppUser? User { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
