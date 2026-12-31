namespace OnlineShop.Services
{
    // Saves product images that the administrator uploads
    public class ImageStorage
    {
        private const long MaxBytes = 2 * 1024 * 1024;

        private readonly IWebHostEnvironment _environment;

        public ImageStorage(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // Returns the address of the saved image, or an error message
        public async Task<(string? Url, string? Error)> SaveAsync(IFormFile file)
        {
            if (file.Length == 0) return (null, "The image file is empty.");
            if (file.Length > MaxBytes) return (null, "The image must be smaller than 2 MB.");

            // The type is decided by the file content, not by its name
            var header = new byte[12];
            await using (var input = file.OpenReadStream())
            {
                await input.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
            }

            var extension = FindExtension(header);
            if (extension == null) return (null, "Only JPG, PNG and WEBP images are allowed.");

            // A random name: the name sent by the browser is never used
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var folder = Path.Combine(_environment.WebRootPath, "images", "uploads");
            Directory.CreateDirectory(folder);

            await using var output = File.Create(Path.Combine(folder, fileName));
            await file.CopyToAsync(output);

            return ($"/images/uploads/{fileName}", null);
        }

        private static string? FindExtension(byte[] header)
        {
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return ".jpg";
            if (header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G') return ".png";
            if (header[0] == 'R' && header[1] == 'I' && header[8] == 'W' && header[9] == 'E') return ".webp";
            return null;
        }
    }
}
