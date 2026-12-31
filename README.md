<div dir="rtl">

# Voltra – חנות אונליין עם עוזר AI

חנות אלקטרוניקה אונליין ב-ASP.NET Core MVC (C#), עם Entity Framework Core, SQLite ועוזר קניות מבוסס AI.

## הפעלה

פותחים את התיקייה ב-VS Code, ואז Terminal → New Terminal:

```
dotnet dev-certs https --trust
dotnet run
```

בהרצה הראשונה החבילות יורדות מהאינטרנט.
האתר נפתח בכתובת: https://localhost:7041

## מסד הנתונים

מסד הנתונים `shop.db` נוצר אוטומטית בהרצה הראשונה, עם 30 מוצרים ומשתמשי בדיקה. כדי להתחיל מחדש: עוצרים את האתר (Ctrl+C), מוחקים את `shop.db` ומריצים שוב.

## משתמשים לבדיקה

| תפקיד | Email | Password |
|---|---|---|
| מנהל | admin@shop.com | Admin123 |
| לקוחה | noa@example.com | Customer123 |
| לקוח | omar@example.com | Customer123 |

## תשלום (סימולציה)

| מספר כרטיס | תוצאה |
|---|---|
| 4242 4242 4242 4242 | תשלום מאושר |
| 4000 0000 0000 0002 | תשלום נדחה |

תוקף: כל תאריך עתידי (MM/YY). קוד אבטחה: 3 ספרות.

## הפעלת עוזר ה-AI

1. יוצרים מפתח (API key) באתר https://aistudio.google.com
2. בתיקיית הפרויקט מריצים:

```
dotnet user-secrets set "Ai:ApiKey" "YOUR_KEY"
```

3. מפעילים מחדש את האתר.

המפתח נשמר מחוץ לתיקיית הפרויקט ולא עולה ל-Git.

ההגדרות נמצאות ב-`appsettings.json`, בחלק `Ai`:
- `Model` – המודל הראשי.
- `FallbackModel` – מודל גיבוי, למקרה שהמודל הראשי עסוק (503) גם אחרי 3 ניסיונות.
- `TimeoutSeconds` – כמה זמן מחכים לתשובה.

## שליחת מיילים

ברירת המחדל: כל מייל נשמר כקובץ `.txt` בתיקייה `emails`.

לשליחה אמיתית דרך SMTP מגדירים את הערכים ב-user-secrets:

```
dotnet user-secrets set "Email:Mode" "Smtp"
dotnet user-secrets set "Email:SmtpHost" "YOUR_SMTP_HOST"
dotnet user-secrets set "Email:SmtpPort" "587"
dotnet user-secrets set "Email:SmtpUser" "YOUR_USER"
dotnet user-secrets set "Email:SmtpPassword" "YOUR_PASSWORD"
```

אם שרת המייל לא זמין, ההזמנה נשמרת כרגיל והכשל נרשם ביומן.

## בונוסים

| # | מה זה עושה | קבצים עיקריים |
|---|---|---|
| 1 | שאלה כללית כמו "טלפון טוב" מחזירה מוצרים מהסוג הזה. ניסיון חוזר כשהשירות עסוק, ומודל גיבוי. | `Services/ShoppingAssistant.cs`, `Services/ChatReader.cs`, `Services/AiClient.cs` |
| 2 | השרת זוכר 6 הודעות אחרונות של השיחה. כפתור **New chat** מנקה אותן, וגם כניסה ויציאה מנקות. | `Services/ChatHistory.cs`, `Controllers/ChatController.cs`, `Views/Shared/_Chat.cshtml`, `wwwroot/js/chat.js` |
| 3 | תשובות בשפת הלקוח: עברית, ערבית או אנגלית. עברית וערבית מוצגות מימין לשמאל. | `Services/ChatText.cs`, `Services/ChatReader.cs`, `wwwroot/js/chat.js` |
| 4 | המלצות אישיות ללקוח מחובר, לפי שמות וקטגוריות של מוצרים שקנה. לא נשלחים שם, מייל או מזהה. | `Services/ShoppingAssistant.cs` |
| 5 | ה-AI מציע מוצר וכמות, השרת בודק, ומופיע כפתור **Add to cart**. המוצר נכנס לעגלה רק אחרי לחיצה. | `Controllers/ChatController.cs`, `Services/ShoppingAssistant.cs`, `wwwroot/js/chat.js` |
| 6 | ביקורות: רק מי שקנה את המוצר יכול לכתוב. דירוג 1–5 וטקסט, ביקורת אחת לכל לקוח למוצר. | `Services/ReviewService.cs`, `Models/Review.cs`, `Views/Shared/_Reviews.cshtml` |
| 7 | ביטול הזמנה בסטטוס Pending או Processing. הסטטוס משתנה והמלאי חוזר באותה טרנזקציה. | `Services/OrderCancelService.cs`, `Controllers/OrderController.cs`, `Views/Order/Details.cshtml` |
| 8 | מיילים אחרי הזמנה חדשה, שינוי סטטוס וביטול. המייל נשלח רק אחרי שהשינוי נשמר. | `Services/EmailService.cs`, `Controllers/CheckoutController.cs`, `Controllers/AdminController.cs` |

## מבנה הפרויקט

| תיקייה | מה יש בה |
|---|---|
| `Models` | המחלקות שהופכות לטבלאות במסד הנתונים |
| `Views` | הדפים שהמשתמש רואה |
| `Controllers` | מקבלים כל בקשה ומחליטים מה להחזיר |
| `ViewModels` | המידע שכל דף צריך, ובדיקות קלט |
| `Data` | החיבור למסד הנתונים ונתוני ההתחלה |
| `Services` | הלוגיקה: עגלה, תשלום, AI, ביקורות, ביטולים ומיילים |
| `wwwroot` | עיצוב, תמונות ו-JavaScript |

</div>