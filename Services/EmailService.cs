using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Data;
using OnlineShop.Models;

namespace OnlineShop.Services
{
    // Settings from appsettings.json ("Email"). The SMTP password is kept in user-secrets only.
    public class EmailSettings
    {
        // "File" (default): each email is saved as a file in the emails folder.
        // "Smtp": each email is sent through a real mail server.
        public string Mode { get; set; } = "File";
        public string From { get; set; } = "shop@voltra.local";
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpUser { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
    }

    // Emails for: a new order, a status change by the admin, and a cancellation.
    // Call these only after the database change is saved.
    public class EmailService
    {
        private readonly ShopDbContext _db;
        private readonly EmailSettings _settings;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<EmailService> _logger;

        public EmailService(ShopDbContext db, IOptions<EmailSettings> options, IWebHostEnvironment env, ILogger<EmailService> logger)
        {
            _db = db;
            _settings = options.Value;
            _env = env;
            _logger = logger;
        }

        public Task OrderPlacedAsync(int orderId) =>
            SendOrderMailAsync(orderId, "Your order is confirmed", "Thank you! We received your order.");

        public Task StatusChangedAsync(int orderId) =>
            SendOrderMailAsync(orderId, "Your order status changed", "The status of your order has changed.");

        public Task CancelledAsync(int orderId) =>
            SendOrderMailAsync(orderId, "Your order was cancelled", "You cancelled this order. The products are back in stock.");

        // Never throws: a failed email must never break an order
        private async Task SendOrderMailAsync(int orderId, string subject, string intro)
        {
            try
            {
                var order = await _db.Orders.AsNoTracking()
                    .Include(o => o.User)
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == orderId);

                if (order?.User == null) return;

                var body = BuildBody(order, intro);
                var fullSubject = $"{subject} (order #{order.Id})";

                if (_settings.Mode == "Smtp")
                {
                    await SendSmtpAsync(order.User.Email, fullSubject, body);
                }
                else
                {
                    await SaveToFileAsync(order.User.Email, fullSubject, body);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "The email for order {OrderId} could not be sent", orderId);
            }
        }

        // Only the order's own details: name, items, total. No other customers' data.
        private static string BuildBody(Order order, string intro)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Hello {FirstName(order.User!.FullName)},");
            sb.AppendLine();
            sb.AppendLine(intro);
            sb.AppendLine($"Order #{order.Id}, placed {order.CreatedAt.ToLocalTime():MMMM d, yyyy HH:mm}");
            sb.AppendLine($"Status: {order.Status}");
            sb.AppendLine();
            foreach (var item in order.Items)
            {
                sb.AppendLine($"- {item.ProductName} x{item.Quantity}");
            }
            sb.AppendLine();
            sb.AppendLine($"Total: {order.Total.ToString("C", CultureInfo.GetCultureInfo("en-US"))}");
            sb.AppendLine();
            sb.AppendLine("Voltra Online Shop");
            return sb.ToString();
        }

        private static string FirstName(string fullName) =>
            string.IsNullOrWhiteSpace(fullName) ? "customer" : fullName.Trim().Split(' ')[0];

        // Saves the email as a .txt file in the emails folder (no real mail is sent)
        private async Task SaveToFileAsync(string to, string subject, string body)
        {
            var folder = Path.Combine(_env.ContentRootPath, "emails");
            Directory.CreateDirectory(folder);

            var fileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.txt";
            var text = $"To: {to}\r\nFrom: {_settings.From}\r\nSubject: {subject}\r\n\r\n{body}";
            // UTF-8 without a byte-order mark, so the first line starts with "To:"
            await File.WriteAllTextAsync(Path.Combine(folder, fileName), text, new UTF8Encoding(false));
        }

        // Sends the email through the mail server set in user-secrets
        private async Task SendSmtpAsync(string to, string subject, string body)
        {
            using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
            {
                EnableSsl = true,
                Timeout = 10000,
                Credentials = new NetworkCredential(_settings.SmtpUser, _settings.SmtpPassword)
            };
            using var message = new MailMessage(_settings.From, to, subject, body);
            await client.SendMailAsync(message);
        }
    }
}
