using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Watches.Areas.Admin.Localization
{
    // Dashboard language (English / Arabic).
    //
    // The English text is the key: T("Orders") returns "الطلبات" when the
    // dashboard is in Arabic and "Orders" otherwise. The Arabic texts live in
    // AdminLang.Ar.cs. The language is kept in a cookie and applied by the
    // middleware in Program.cs to every /Admin request.
    public static partial class AdminLang
    {
        public const string Cookie = "admin_lang";

        public static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

        // Egyptian Arabic culture: Gregorian calendar, Arabic month names.
        public static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-EG");

        public static bool IsArabic =>
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        public static string Code => IsArabic ? "ar" : "en";
        public static string Dir => IsArabic ? "rtl" : "ltr";

        // Culture used for dates and month names in the dashboard
        public static CultureInfo DateCulture => IsArabic ? Arabic : CultureInfo.InvariantCulture;

        // English keys that had no Arabic text (shown on /Admin/Language/Missing in Development)
        public static readonly ConcurrentDictionary<string, byte> Missing = new();

        public static string T(string english)
        {
            if (!IsArabic || string.IsNullOrEmpty(english)) return english;
            if (Ar.TryGetValue(english, out var ar)) return ar;
            Missing.TryAdd(english, 0);
            return english;
        }

        // T("Order #{0} was saved.", id)
        public static string T(string english, params object?[] args) =>
            string.Format(CultureInfo.InvariantCulture, T(english), args);

        // Number + noun: N(3, "product", "products") → "3 products" / "3 منتجات".
        // Arabic: 2–10 takes the plural, everything else the singular form.
        public static string N(int n, string one, string many)
        {
            var num = n.ToString("N0", CultureInfo.InvariantCulture);
            if (!IsArabic) return $"{num} {(n == 1 ? one : many)}";
            return $"{num} {(n >= 2 && n <= 10 ? T(many) : T(one))}";
        }

        // Texts used by the dashboard's JavaScript, sent to the page as window.L
        public static Dictionary<string, string> JsTexts() =>
            IsArabic
                ? JsKeys.ToDictionary(k => k, k => T(k))
                : new Dictionary<string, string>();

        private static readonly string[] JsKeys =
        {
            "Cancel", "Delete", "Are you sure?",
            "Over 5 MB", "Not an image", "images selected",
            "file(s) are not a JPG/PNG/WEBP/GIF under 5 MB.",
            "Nothing to search on this page.", "result(s) on this page",
            "Show as table", "Hide table", "product", "products", "orders", "order",
            "Theme", "Light", "Dark", "Automatic", "Sidebar collapsed", "Sidebar expanded",
            "Show password", "Hide password",
            "Today", "Yesterday", "Online", "Offline", "Sending…", "Could not send the message.",
            "Message is empty.", "No messages yet. Say hello!", "Seen", "Sent",
            "Copied", "Revenue", "Orders",
        };
    }

    // Lets the [Display] names and validation messages of the models use the
    // same Arabic texts (see AddDataAnnotationsLocalization in Program.cs).
    public class AdminStringLocalizer : IStringLocalizer
    {
        public static readonly AdminStringLocalizer Instance = new();

        public LocalizedString this[string name] => new(name, AdminLang.T(name), false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.CurrentCulture, AdminLang.T(name), arguments), false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            Enumerable.Empty<LocalizedString>();
    }
}
