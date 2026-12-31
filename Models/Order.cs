namespace OnlineShop.Models
{
    public enum OrderStatus
    {
        Pending,
        Processing,
        Shipped,
        Delivered,

        // Set by the customer (order cancellation). A cancelled order cannot be reopened.
        Cancelled
    }

    // Which statuses the admin may choose, and which orders a customer may cancel
    public static class OrderStatusRules
    {
        // The admin never chooses Cancelled: only the customer cancels an order
        public static readonly OrderStatus[] AdminChoices =
        {
            OrderStatus.Pending, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered
        };

        public static bool CanCustomerCancel(OrderStatus status) =>
            status == OrderStatus.Pending || status == OrderStatus.Processing;
    }

    // An order is created only after a successful payment
    public class Order
    {
        public int Id { get; set; }

        // Unique in the database: one checkout can never create two orders
        public Guid CheckoutId { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public decimal Total { get; set; }

        public List<OrderItem> Items { get; set; } = new();
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Copied at purchase time, so later product changes do not affect old orders
        public string ProductName { get; set; } = string.Empty;
        public decimal OriginalPrice { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}
