using Microsoft.AspNetCore.Identity;
using OnlineShop.Models;

namespace OnlineShop.Data
{
    // Fills an empty database with sample data.
    // To start over: stop the site, delete shop.db and run again.
    public static class DbSeeder
    {
        public static void Seed(ShopDbContext db, IPasswordHasher<User> hasher)
        {
            db.Database.EnsureCreated();
            if (db.Users.Any()) return;

            var categories = new[] { "Laptops", "Smartphones", "Audio", "Wearables", "Accessories" }
                .ToDictionary(name => name, name => new Category { Name = name });

            var products = CreateProducts(categories);
            var customers = CreateUsers(db, hasher);

            db.Categories.AddRange(categories.Values);
            db.Products.AddRange(products);
            AddSampleOrders(db, customers, products);

            db.SaveChanges();
        }

        // Accounts for testing only
        private static List<User> CreateUsers(ShopDbContext db, IPasswordHasher<User> hasher)
        {
            User Create(string name, string email, string password, string role)
            {
                var user = new User { FullName = name, Email = email, Role = role };
                user.PasswordHash = hasher.HashPassword(user, password);
                db.Users.Add(user);
                return user;
            }

            Create("Shop Manager", "admin@shop.com", "Admin123", Roles.Administrator);

            return new List<User>
            {
                Create("Noa Levi", "noa@example.com", "Customer123", Roles.Customer),
                Create("Omar Haddad", "omar@example.com", "Customer123", Roles.Customer)
            };
        }

        // A few old orders, so the order history and "popular" have something to show
        private static void AddSampleOrders(ShopDbContext db, List<User> customers, List<Product> products)
        {
            void Add(User customer, int daysAgo, OrderStatus status, params (string Name, int Quantity)[] items)
            {
                var orderItems = items.Select(i =>
                {
                    var product = products.Single(p => p.Name == i.Name);
                    return new OrderItem
                    {
                        Product = product,
                        ProductName = product.Name,
                        OriginalPrice = product.Price,
                        UnitPrice = product.Price,
                        Quantity = i.Quantity
                    };
                }).ToList();

                db.Orders.Add(new Order
                {
                    CheckoutId = Guid.NewGuid(),
                    User = customer,
                    CreatedAt = DateTime.UtcNow.AddDays(-daysAgo),
                    Status = status,
                    Items = orderItems,
                    Total = orderItems.Sum(i => i.UnitPrice * i.Quantity)
                });
            }

            Add(customers[0], 21, OrderStatus.Delivered, ("Lenovo IdeaPad Slim 5", 1), ("Logitech MX Master 3S", 2));
            Add(customers[0], 3, OrderStatus.Processing, ("JBL Flip 6", 1));
            Add(customers[1], 12, OrderStatus.Delivered, ("Samsung Galaxy S24", 2), ("Anker 737 Power Bank", 1));
            Add(customers[1], 1, OrderStatus.Pending, ("Sony WH-1000XM5", 1), ("Samsung T7 SSD 1 TB", 3));
        }

        private static List<Product> CreateProducts(Dictionary<string, Category> categories)
        {
            Product Create(string category, string name, decimal price, int stock, string image,
                string description, string specifications, decimal? discountPrice = null)
            {
                return new Product
                {
                    Category = categories[category],
                    Name = name,
                    Price = price,
                    StockQuantity = stock,
                    ImageUrl = "/images/products/" + image,
                    Description = description,
                    Specifications = specifications,

                    // Sample discounts last 7 days from the first run
                    DiscountPrice = discountPrice,
                    DiscountStart = discountPrice == null ? null : DateTime.UtcNow,
                    DiscountEnd = discountPrice == null ? null : DateTime.UtcNow.AddDays(7)
                };
            }

            return new List<Product>
            {
                Create("Laptops", "Dell XPS 13", 1299m, 8, "dell-xps-13.jpg",
                    "Slim aluminium laptop for work and study, with a bright screen and long battery life.",
                    "Screen: 13.4 inch\nProcessor: Intel Core Ultra 7 155H\nRAM: 16 GB\nStorage: 512 GB SSD\nWeight: 1.19 kg", discountPrice: 1149m),

                Create("Laptops", "Apple MacBook Air 13 M3", 1099m, 12, "apple-macbook-air-13-m3.jpg",
                    "Silent, fanless laptop that is easy to carry all day.",
                    "Screen: 13.6 inch\nProcessor: Apple M3\nRAM: 16 GB\nStorage: 256 GB SSD\nWeight: 1.24 kg\nBattery life: up to 18 hours"),

                Create("Laptops", "Lenovo ThinkPad X1 Carbon", 1849m, 4, "lenovo-thinkpad-x1-carbon.jpg",
                    "Light business laptop with an excellent keyboard.",
                    "Screen: 14 inch\nProcessor: Intel Core Ultra 7 155U\nRAM: 32 GB\nStorage: 1 TB SSD\nWeight: 1.09 kg"),

                Create("Laptops", "Lenovo IdeaPad Slim 5", 749m, 15, "lenovo-ideapad-slim-5.jpg",
                    "Balanced laptop for students: fast, light and affordable.",
                    "Screen: 14 inch\nProcessor: AMD Ryzen 7 8845HS\nRAM: 16 GB\nStorage: 512 GB SSD\nWeight: 1.46 kg"),

                Create("Laptops", "Acer Aspire 5", 599m, 10, "acer-aspire-5.jpg",
                    "Everyday laptop with a large screen and a full set of ports.",
                    "Screen: 15.6 inch\nProcessor: Intel Core i5-1335U\nRAM: 16 GB\nStorage: 512 GB SSD", discountPrice: 549m),

                Create("Laptops", "HP Pavilion 15", 549m, 9, "hp-pavilion-15.jpg",
                    "Simple home laptop for browsing, documents and video.",
                    "Screen: 15.6 inch\nProcessor: AMD Ryzen 5 7530U\nRAM: 8 GB\nStorage: 512 GB SSD"),

                Create("Laptops", "ASUS ROG Zephyrus G14", 1599m, 1, "asus-rog-zephyrus-g14.jpg",
                    "Compact gaming laptop with a dedicated graphics card.",
                    "Screen: 14 inch OLED, 120 Hz\nProcessor: AMD Ryzen 9 8945HS\nGraphics: NVIDIA GeForce RTX 4060\nRAM: 16 GB\nStorage: 1 TB SSD\nWeight: 1.5 kg"),

                Create("Smartphones", "Samsung Galaxy S24", 799m, 14, "samsung-galaxy-s24.jpg",
                    "Compact flagship phone with a smooth display.",
                    "Screen: 6.2 inch, 120 Hz\nRAM: 8 GB\nStorage: 128 GB\nMain camera: 50 MP\nBattery: 4000 mAh", discountPrice: 699m),

                Create("Smartphones", "Apple iPhone 15", 699m, 11, "apple-iphone-15.jpg",
                    "Reliable phone with a sharp camera and USB-C charging.",
                    "Screen: 6.1 inch\nProcessor: Apple A16 Bionic\nStorage: 128 GB\nMain camera: 48 MP"),

                Create("Smartphones", "Google Pixel 8a", 499m, 7, "google-pixel-8a.jpg",
                    "Clean Android phone, known for its photos.",
                    "Screen: 6.1 inch, 120 Hz\nProcessor: Google Tensor G3\nRAM: 8 GB\nStorage: 128 GB\nMain camera: 64 MP\nBattery: 4492 mAh"),

                Create("Smartphones", "Xiaomi Redmi Note 13", 229m, 20, "xiaomi-redmi-note-13.jpg",
                    "Big screen and big battery for a small price.",
                    "Screen: 6.67 inch, 120 Hz\nRAM: 8 GB\nStorage: 256 GB\nMain camera: 108 MP\nBattery: 5000 mAh"),

                Create("Smartphones", "OnePlus 12", 799m, 0, "oneplus-12.jpg",
                    "Very fast phone with rapid charging.",
                    "Screen: 6.82 inch, 120 Hz\nProcessor: Snapdragon 8 Gen 3\nRAM: 12 GB\nStorage: 256 GB\nMain camera: 50 MP\nBattery: 5400 mAh"),

                Create("Smartphones", "Samsung Galaxy A15", 179m, 25, "samsung-galaxy-a15.jpg",
                    "Basic phone for calls, messages and social apps.",
                    "Screen: 6.5 inch, 90 Hz\nStorage: 128 GB\nMain camera: 50 MP\nBattery: 5000 mAh"),

                Create("Audio", "Sony WH-1000XM5", 399m, 9, "sony-wh-1000xm5.jpg",
                    "Comfortable headphones that block the noise around you.",
                    "Type: Over-ear, wireless\nNoise cancelling: Yes\nBattery life: up to 30 hours\nWeight: 250 g", discountPrice: 329m),

                Create("Audio", "Bose QuietComfort Ultra", 429m, 0, "bose-quietcomfort-ultra.jpg",
                    "Soft over-ear headphones for travel and long listening.",
                    "Type: Over-ear, wireless\nNoise cancelling: Yes\nBattery life: up to 24 hours"),

                Create("Audio", "JBL Tune 520BT", 49m, 30, "jbl-tune-520bt.jpg",
                    "Light on-ear headphones with a battery that lasts for days.",
                    "Type: On-ear, wireless\nNoise cancelling: No\nBattery life: up to 57 hours"),

                Create("Audio", "Apple AirPods Pro 2", 249m, 16, "apple-airpods-pro-2.jpg",
                    "Small earbuds with noise cancelling and a charging case.",
                    "Type: In-ear, wireless\nNoise cancelling: Yes\nBattery life: up to 6 hours"),

                Create("Audio", "JBL Flip 6", 129m, 18, "jbl-flip-6.jpg",
                    "Portable speaker for the pool, the park and the kitchen.",
                    "Type: Bluetooth speaker\nWater resistance: IP67\nBattery life: up to 12 hours\nWeight: 550 g"),

                Create("Audio", "Sonos Era 100", 249m, 6, "sonos-era-100.jpg",
                    "Home speaker with clear stereo sound.",
                    "Type: Wi-Fi and Bluetooth speaker\nPower: Wall socket"),

                Create("Wearables", "Apple Watch SE", 249m, 10, "apple-watch-se.jpg",
                    "Smart watch for notifications, workouts and safety.",
                    "Case size: 40 mm\nBattery life: up to 18 hours\nGPS: Yes\nWater resistance: 50 m\nWorks with: iPhone"),

                Create("Wearables", "Samsung Galaxy Watch6", 229m, 8, "samsung-galaxy-watch6.jpg",
                    "Round smart watch that tracks sleep and training.",
                    "Case size: 40 mm\nBattery life: up to 40 hours\nGPS: Yes\nWater resistance: 50 m\nWorks with: Android", discountPrice: 189m),

                Create("Wearables", "Garmin Forerunner 265", 449m, 5, "garmin-forerunner-265.jpg",
                    "Running watch with training plans and accurate GPS.",
                    "Screen: 1.3 inch AMOLED\nBattery life: up to 13 days\nGPS: Yes\nWater resistance: 50 m\nWorks with: Android and iPhone"),

                Create("Wearables", "Fitbit Charge 6", 159m, 13, "fitbit-charge-6.jpg",
                    "Slim tracker for steps, heart rate and sleep.",
                    "Battery life: up to 7 days\nGPS: Yes\nWater resistance: 50 m\nWorks with: Android and iPhone"),

                Create("Wearables", "Xiaomi Smart Band 8", 45m, 35, "xiaomi-smart-band-8.jpg",
                    "Low-cost tracker that rarely needs charging.",
                    "Screen: 1.62 inch AMOLED\nBattery life: up to 16 days\nWater resistance: 50 m\nWorks with: Android and iPhone"),

                Create("Accessories", "Logitech MX Master 3S", 99m, 17, "logitech-mx-master-3s.jpg",
                    "Quiet, precise mouse for long work days.",
                    "Connection: Bluetooth and USB receiver\nSensor: 8000 DPI\nBattery life: up to 70 days"),

                Create("Accessories", "Keychron K2", 89m, 12, "keychron-k2.jpg",
                    "Compact mechanical keyboard for typing and coding.",
                    "Type: Mechanical\nKeys: 84\nConnection: Bluetooth and USB-C\nBattery: 4000 mAh"),

                Create("Accessories", "Anker 737 Power Bank", 149m, 11, "anker-737-power-bank.jpg",
                    "Strong power bank that can also charge a laptop.",
                    "Capacity: 24000 mAh\nMaximum power: 140 W\nPorts: 2 USB-C, 1 USB-A"),

                Create("Accessories", "Samsung T7 SSD 1 TB", 109m, 22, "samsung-t7-ssd-1tb.jpg",
                    "Pocket-size drive for backups and large files.",
                    "Storage: 1 TB\nSpeed: up to 1050 MB/s\nConnection: USB-C\nWeight: 58 g"),

                Create("Accessories", "Dell UltraSharp U2723QE", 579m, 3, "dell-ultrasharp-u2723qe.jpg",
                    "Sharp desktop monitor that connects with one cable.",
                    "Screen: 27 inch\nResolution: 3840 x 2160\nConnection: USB-C, HDMI, DisplayPort"),

                Create("Accessories", "Logitech C920", 69m, 19, "logitech-c920.jpg",
                    "Clear webcam for lessons and video meetings.",
                    "Resolution: 1080p at 30 fps\nConnection: USB-A\nMicrophone: Stereo")
            };
        }
    }
}
