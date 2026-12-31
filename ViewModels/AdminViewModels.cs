using OnlineShop.Models;

namespace OnlineShop.ViewModels
{
    public class AdminHomeViewModel
    {
        public int ProductCount { get; set; }
        public int CustomerCount { get; set; }
        public int OpenOrderCount { get; set; }
        public List<Product> LowStock { get; set; } = new();
        public List<Order> RecentOrders { get; set; } = new();
        public bool AiFailureIsOn { get; set; }
    }

    public class CustomerRow
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int OrderCount { get; set; }
    }
}
