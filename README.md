<div dir="rtl">

# Voltra – חנות אונליין עם עוזר AI

## הפעלה ראשונה

פתחי את התיקייה ב-VS Code, ואז Terminal → New Terminal:

```
dotnet dev-certs https --trust
dotnet run
```

בפעם הראשונה יורדת החבילה של Entity Framework Core, ולכן צריך אינטרנט.
האתר נפתח בכתובת: https://localhost:7041

## מסד הנתונים

מסד הנתונים `shop.db` נוצר לבד עם 30 מוצרים. כדי להתחיל מחדש: עצרי את האתר (Ctrl+C), מחקי את `shop.db` והריצי שוב.

**חשוב:** הגרסה הזו מוסיפה טבלה חדשה (`Reviews`) וסטטוס חדש (`Cancelled`). `EnsureCreated` לא מוסיף טבלאות לקובץ שכבר קיים, ולכן צריך למחוק את `shop.db` פעם אחת לפני ההרצה הראשונה של הגרסה הזו.

## משתמשים לבדיקה

| תפקיד | Email | Password |
|---|---|---|
| מנהל | admin@shop.com | Admin123 |
| לקוחה | noa@example.com | Customer123 |
| לקוח | omar@example.com | Customer123 |

נועה קנתה את ה-Lenovo IdeaPad ויש לה הזמנה בטיפול (ניתן לבטל). עומר קנה את Samsung Galaxy S24.

## הפעלת הצ'אט

1. צרי מפתח (API key) באתר https://aistudio.google.com
2. הריצי בתיקיית הפרויקט:

```
dotnet user-secrets set "Ai:ApiKey" "YOUR_KEY"
```

3. הפעילי מחדש את האתר.

המפתח נשמר מחוץ לתיקיית הפרויקט, ולכן הוא לא יוגש בטעות. אין לכתוב אותו בקוד ואין להדפיס אותו.

ההגדרות נמצאות ב-`appsettings.json`, בחלק `Ai`:
- `Model` – המודל הראשי.
- `FallbackModel` – מודל גיבוי. אם המודל הראשי עדיין עסוק (503) אחרי 3 ניסיונות, מנסים אותו פעם אחת.
- `TimeoutSeconds` – כמה זמן מחכים לתשובה.

## שליחת מיילים

ברירת המחדל: כל מייל נשמר כקובץ `.txt` בתיקייה `emails` (התיקייה בקובץ `.gitignore`, לכן היא לא תעלה ל-Git).

כדי לשלוח מייל אמיתי דרך שרת SMTP, מגדירים את הערכים ב-user-secrets (לא בקובץ):

```
dotnet user-secrets set "Email:Mode" "Smtp"
dotnet user-secrets set "Email:SmtpHost" "YOUR_SMTP_HOST"
dotnet user-secrets set "Email:SmtpPort" "587"
dotnet user-secrets set "Email:SmtpUser" "YOUR_USER"
dotnet user-secrets set "Email:SmtpPassword" "YOUR_PASSWORD"
```

כשלא מגדירים `Mode`, נשמר קובץ. אם השרת לא זמין, ההזמנה נשארת תקינה והכשל נרשם ביומן בלבד.

## בונוסים

| # | מה זה עושה | קבצים עיקריים |
|---|---|---|
| 1 | שאלה כללית כמו "טלפון טוב" מחזירה מוצרים מהסוג הזה. ניסיון חוזר כשהשירות עסוק, ומודל גיבוי. | `Services/ShoppingAssistant.cs`, `Services/ChatReader.cs`, `Services/AiClient.cs` |
| 2 | השרת זוכר 6 הודעות אחרונות של השיחה. כפתור **New chat** מנקה אותן, וגם כניסה ויציאה מנקות. תקציב חדש מחליף תקציב ישן, ותקציב של סוג מוצר לא מגביל סוג אחר. | `Services/ChatHistory.cs`, `Controllers/ChatController.cs`, `Views/Shared/_Chat.cshtml`, `wwwroot/js/chat.js`, `Controllers/AccountController.cs` |
| 3 | התשובות בשפת הלקוח: עברית, ערבית או אנגלית, כולל הודעות קבועות. עברית וערבית מוצגות מימין לשמאל. תקציב ו-RAM מזוהים גם בעברית ובערבית. | `Services/ChatText.cs`, `Services/ChatReader.cs`, `wwwroot/js/chat.js` |
| 4 | המלצות אישיות, רק ללקוחה או ללקוח מחוברים. ה-AI מקבל רק שמות וקטגוריות של מוצרים מההזמנות שלהם (לא מבוטלות). לא נשלחים שם, מייל או מזהה. | `Services/ShoppingAssistant.cs` (`FindPurchasesAsync`, `DescribePurchases`) |
| 5 | ה-AI מציע מוצר וכמות, והשרת בודק. מופיע כפתור **Add to cart**, והמוצר נכנס לעגלה רק אחרי לחיצה. | `Controllers/ChatController.cs` (`AddToCart`), `Services/ShoppingAssistant.cs` (`AddSuggestion`), `wwwroot/js/chat.js` |
| 6 | ביקורת: רק מי שקנתה מוצר (בהזמנה שלא בוטלה) יכולה לכתוב. דירוג 1–5 וטקסט קצר. ביקורת אחת לכל לקוחה למוצר, בדיקה בשרת וגם אינדקס ייחודי במסד. מוצגים ממוצע, מספר וביקורות. | `Services/ReviewService.cs`, `Models/Review.cs`, `Views/Shared/_Reviews.cshtml`, `Controllers/ProductController.cs` |
| 7 | ביטול הזמנה: רק הלקוחה או הלקוח של ההזמנה, רק בסטטוס Pending או Processing, ורק אחרי אישור. הסטטוס משתנה והמלאי חוזר באותה טרנזקציה, פעם אחת בלבד. הזמנה מבוטלת לא נפתחת מחדש. מנהל בוחר רק Pending, Processing, Shipped או Delivered. ביטול לא נספר ב"הכי פופולרי". | `Services/OrderCancelService.cs`, `Controllers/OrderController.cs`, `Views/Order/Details.cshtml`, `Controllers/AdminController.cs`, `Views/Admin/Order.cshtml`, `Models/Order.cs` (`OrderStatusRules`) |
| 8 | מיילים אחרי הזמנה חדשה, שינוי סטטוס בידי מנהל, וביטול. המייל נשלח רק אחרי שהשינוי נשמר. כשל במייל לא פוגע בהזמנה. | `Services/EmailService.cs`, `Controllers/CheckoutController.cs`, `Controllers/AdminController.cs`, `Controllers/OrderController.cs`, `appsettings.json` |

## איפה נמצא כל דבר

| תיקייה | מה יש בה |
|---|---|
| `Models` | המחלקות שהופכות לטבלאות במסד הנתונים (כולל `Review`) |
| `Views` | הדפים שהמשתמש רואה |
| `Controllers` | מקבלים כל בקשה ומחליטים מה להחזיר |
| `ViewModels` | המידע המדויק שכל דף צריך, ובדיקות קלט |
| `Data` | החיבור למסד הנתונים ונתוני ההתחלה |
| `Services` | הלוגיקה: עגלה, תשלום, AI, ביקורות, ביטולים ומיילים |
| `wwwroot` | עיצוב, תמונות ו-JavaScript (כולל הצ'אט) |
| `emails` | מיילים שנשמרו כקבצים (נוצרת אוטומטית, לא ב-Git) |


</div>
