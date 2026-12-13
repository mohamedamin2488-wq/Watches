using System.Globalization;
using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin
{
    // Formatting shared by the dashboard pages (follows the dashboard language).
    public static class AdminUi
    {
        public const int LowStock = 5;
        public const int PageSize = 15;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Money(decimal v) => "$" + v.ToString("N2", Inv);
        public static string Num(int v) => v.ToString("N0", Inv);
        public static string Date(DateTime d) => d.ToString("dd MMM yyyy", DateCulture);
        public static string ShortDate(DateTime d) => d.ToString("dd MMM", DateCulture);
        public static string DateTimeText(DateTime d) => d.ToString("dd MMM yyyy, hh:mm tt", DateCulture);
        public static string DayTime(DateTime d) => d.ToString("dd MMM, hh:mm tt", DateCulture);
        public static string Time(DateTime d) => d.ToString("hh:mm tt", DateCulture);
        public static string LongDate(DateTime d) => d.ToString("dddd, d MMMM yyyy", DateCulture);
        public static string MonthLabel(DateTime d) => d.ToString("MMM yy", DateCulture);
        public static string InputDate(DateTime? d) => d?.ToString("yyyy-MM-dd", Inv) ?? "";

        // +12.5% / -3% compared with an earlier value (null when there is nothing to compare)
        public static decimal? Change(decimal now, decimal before) =>
            before == 0 ? null : Math.Round((now - before) / before * 100, 1);

        public static string Percent(decimal v) => (v > 0 ? "+" : "") + v.ToString("0.#", Inv) + "%";

        public static string Initial(string? name) =>
            string.IsNullOrWhiteSpace(name) ? "?" : name.Trim().Substring(0, 1).ToUpperInvariant();

        // ---- Orders: the status comes from the delivery date ----
        public enum OrderState { Pending, Scheduled, Delivered }

        public static OrderState State(DateTime? delivery, DateTime? now = null)
        {
            var today = (now ?? DateTime.Now).Date;
            if (delivery == null) return OrderState.Pending;
            return delivery.Value.Date <= today ? OrderState.Delivered : OrderState.Scheduled;
        }

        public static (string Label, string Css, string Icon) StatusPill(OrderState s) => s switch
        {
            OrderState.Delivered => (T("Delivered"), "pill-success", "bi-check2-circle"),
            OrderState.Scheduled => (T("Scheduled"), "pill-info", "bi-calendar-event"),
            _ => (T("Pending"), "pill-warning", "bi-hourglass-split"),
        };

        // ---- Products: stock level ----
        public static (string Label, string Css) StockPill(int qty) =>
            qty <= 0 ? (T("Out of stock"), "pill-danger")
            : qty <= LowStock ? (T("Low · {0} left", qty), "pill-warning")
            : (T("{0} in stock", qty), "pill-success");
    }
}
