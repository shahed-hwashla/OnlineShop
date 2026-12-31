using System.Text.RegularExpressions;

namespace OnlineShop.Services
{
    // The messages that the server writes itself, in the language of the customer.
    // If a message is missing in a language, the English text is used.
    public static class ChatText
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Messages = new()
        {
            ["NothingFound"] = new()
            {
                ["en"] = "No suitable products were found in our shop. Try a different budget or fewer requirements.",
                ["he"] = "לא נמצאו מוצרים מתאימים בחנות. נסו תקציב אחר או פחות דרישות.",
                ["ar"] = "لم نجد منتجات مناسبة في متجرنا. جرّب ميزانية أخرى أو شروطاً أقل.",
            },
            ["RecommendIntro"] = new()
            {
                ["en"] = "These products match your request:",
                ["he"] = "אלה המוצרים שמתאימים לבקשה שלכם:",
                ["ar"] = "هذه المنتجات تناسب طلبك:",
            },
            ["CompareIntro"] = new()
            {
                ["en"] = "Here is the comparison:",
                ["he"] = "זו ההשוואה:",
                ["ar"] = "هذه هي المقارنة:",
            },
            ["InfoIntro"] = new()
            {
                ["en"] = "Here is what we know about it:",
                ["he"] = "הנה מה שאנחנו יודעים על המוצר:",
                ["ar"] = "إليك ما نعرفه عن هذا المنتج:",
            },
            ["CompareNeedTwo"] = new()
            {
                ["en"] = "I can compare two products that are sold in our shop. Please write both product names.",
                ["he"] = "אני יכול להשוות בין שני מוצרים שנמכרים בחנות. כתבו את שמות שני המוצרים.",
                ["ar"] = "أستطيع مقارنة منتجين يُباعان في متجرنا. يرجى كتابة اسمي المنتجين.",
            },
            ["NotFound"] = new()
            {
                ["en"] = "I could not find this product in our shop.",
                ["he"] = "לא מצאתי את המוצר הזה בחנות שלנו.",
                ["ar"] = "لم أجد هذا المنتج في متجرنا.",
            },
            ["Help"] = new()
            {
                ["en"] = "I can help you find, compare and learn about products in our shop.",
                ["he"] = "אני יכול לעזור לכם למצוא, להשוות וללמוד על מוצרים בחנות שלנו.",
                ["ar"] = "أستطيع مساعدتك في إيجاد المنتجات ومقارنتها والتعرف عليها في متجرنا.",
            },
            ["AddIntro"] = new()
            {
                ["en"] = "Press the button to add this product to your cart.",
                ["he"] = "לחצו על הכפתור כדי להוסיף את המוצר לעגלה.",
                ["ar"] = "اضغط الزر لإضافة هذا المنتج إلى سلة التسوق.",
            },
            ["AddNotFound"] = new()
            {
                ["en"] = "I could not find a product to add. Please write the product name.",
                ["he"] = "לא מצאתי מוצר להוספה. כתבו את שם המוצר.",
                ["ar"] = "لم أجد منتجا لإضافته. يرجى كتابة اسم المنتج.",
            },
            ["AddOutOfStock"] = new()
            {
                ["en"] = "This product is out of stock.",
                ["he"] = "המוצר אזל מהמלאי.",
                ["ar"] = "هذا المنتج غير متوفر حاليا.",
            },
            ["AddTooMany"] = new()
            {
                ["en"] = "Only {0} left in stock. Please ask for a smaller quantity.",
                ["he"] = "נשארו רק {0} במלאי. בקשו כמות קטנה יותר.",
                ["ar"] = "المتوفر منه {0} فقط. يرجى طلب كمية أقل.",
            },
            ["NotAvailable"] = new()
            {
                ["en"] = "Not available",
                ["he"] = "לא זמין",
                ["ar"] = "غير متوفر",
            },
        };

        // "he" for Hebrew, "ar" for Arabic, otherwise "en". Looks at the letters of the customer's text.
        public static string Language(string text)
        {
            if (Regex.IsMatch(text, @"\p{IsHebrew}")) return "he";
            return Regex.IsMatch(text, @"\p{IsArabic}") ? "ar" : "en";
        }

        // The message in the given language, or in English if that language is missing
        public static string Get(string key, string language) =>
            Messages[key].TryGetValue(language, out var text) ? text : Messages[key]["en"];
    }
}
