namespace OnlineShop.Models
{
    public static class Roles
    {
        public const string Administrator = "Administrator";
        public const string Customer = "Customer";
    }

    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // Only a one-way hash is stored, never the password itself
        public string PasswordHash { get; set; } = string.Empty;

        public string Role { get; set; } = Roles.Customer;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<Order> Orders { get; set; } = new();
    }
}
