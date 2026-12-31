using System.Globalization;
using System.Text.RegularExpressions;

namespace OnlineShop.Services
{
    // Reads the customer's words to find the kind of product they mean, the budget and the RAM.
    // Works in English, Hebrew and Arabic. The server uses this for its own checks, so the AI cannot decide these.
    public static class ChatReader
    {
        // Words for each category. The first category that matches wins.
        private static readonly (string Category, string[] Words)[] CategoryWords =
        {
            ("Laptops", new[] { "laptop", "laptops", "notebook", "לפטופ", "מחשב נייד", "لابتوب", "حاسوب محمول", "كمبيوتر محمول" }),
            ("Smartphones", new[] { "phone", "phones", "smartphone", "mobile", "טלפון", "סמארטפון", "هاتف", "جوال", "موبايل" }),
            ("Audio", new[] { "headphone", "headphones", "earbuds", "speaker", "headset", "אוזניות", "רמקול", "سماعة", "سماعات" }),
            ("Wearables", new[] { "watch", "watches", "smartwatch", "tracker", "שעון", "צמיד", "ساعة", "سوار" }),
            ("Accessories", new[] { "mouse", "keyboard", "power bank", "ssd", "monitor", "webcam", "עכבר", "מקלדת", "מסך", "ماوس", "لوحة مفاتيح", "شاحن" }),
        };

        // "under $800", "עד 800", "أقل من 800". A number followed by a unit (such as "16 GB") is not a budget.
        private static readonly Regex BudgetRegex = new(
            @"(?:under|below|less than|up to|at most|max(?:imum)?(?: of)?|budget(?: of| is)?|cheaper than|no more than|עד|מתחת ל-?|أقل من|تحت|حتى|بحد أقصى|ميزانية)\s*\$?\s*(\d[\d,]*(?:\.\d+)?)(?![\d.,]*\d)(?!\s*(?:gb|tb|kg|g\b|hour|inch|hz|mah|mp|w\b|""|ג׳יגה|ג'יגה|جيجا|غيغا))",
            RegexOptions.IgnoreCase);

        // The unit of RAM in English, Hebrew or Arabic
        private const string GbUnit = @"(?:GB|ג׳יגה|ג'יגה|جيجا(?:بايت)?|غيغا(?:بايت)?)";
        private const string RamWord = @"(?:RAM|זיכרון|رام|ذاكرة)";

        // "16 GB RAM", "16 ג׳יגה זיכרון" or "RAM 16 GB", "זיכרון 16 GB"
        private static readonly Regex RamBeforeRegex = new($@"(\d+)\s*{GbUnit}\s*{RamWord}", RegexOptions.IgnoreCase);
        private static readonly Regex RamAfterRegex = new($@"{RamWord}\s*(\d+)\s*{GbUnit}", RegexOptions.IgnoreCase);

        // The category named in the text, such as "Smartphones" for "a good phone". Null if none.
        public static string? FindCategory(string text) =>
            CategoryWords.FirstOrDefault(c => c.Words.Any(word => HasWord(text, word))).Category;

        // The budget named in the text, such as 800 for "under $800". Null if none.
        public static decimal? FindBudget(string text)
        {
            var match = BudgetRegex.Match(text);

            return match.Success
                && decimal.TryParse(match.Groups[1].Value.Replace(",", ""), CultureInfo.InvariantCulture, out var budget)
                    ? budget
                    : null;
        }

        // The RAM in GB named in the text, such as 16 for "16 GB RAM". Null if none.
        public static int? FindRamGb(string text)
        {
            var match = RamBeforeRegex.Match(text);
            if (!match.Success) match = RamAfterRegex.Match(text);

            return match.Success && int.TryParse(match.Groups[1].Value, out var gb) ? gb : null;
        }

        // English words must match whole words, so "phone" does not match "headphone".
        // Hebrew and Arabic are matched inside the text, because they can have a prefix such as "ה" (the).
        private static bool HasWord(string text, string word) =>
            word.Any(c => c > 127)
                ? text.Contains(word, StringComparison.OrdinalIgnoreCase)
                : Regex.IsMatch(text, $@"(?<![a-z]){Regex.Escape(word)}(?![a-z])", RegexOptions.IgnoreCase);
    }
}
