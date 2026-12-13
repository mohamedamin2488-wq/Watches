namespace Watches.Services
{
    // Store details shown on the website (header, footer, contact page …).
    // Edit them in appsettings.json → "Store". Empty values are simply hidden.
    public class StoreSettings
    {
        public string Name { get; set; } = "Your Watches";
        public string Tagline { get; set; } = "Smart watches, cameras and accessories";
        public string Description { get; set; } =
            "Shop smart watches, cameras and accessories online. Browse the latest products, order in minutes and pay cash on delivery.";

        public string Currency { get; set; } = "$";

        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? WhatsApp { get; set; }
        public string? Address { get; set; }
        public string? OpeningHours { get; set; }

        public string? Facebook { get; set; }
        public string? Instagram { get; set; }
        public string? Twitter { get; set; }
        public string? TikTok { get; set; }

        public string Price(decimal value) =>
            Currency + value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);

        public bool HasSocial =>
            !string.IsNullOrWhiteSpace(Facebook) || !string.IsNullOrWhiteSpace(Instagram) ||
            !string.IsNullOrWhiteSpace(Twitter) || !string.IsNullOrWhiteSpace(TikTok);

        // wa.me link from a phone number like "+20 100 123 4567"
        public string? WhatsAppLink =>
            string.IsNullOrWhiteSpace(WhatsApp) ? null
            : "https://wa.me/" + new string(WhatsApp.Where(char.IsDigit).ToArray());
    }
}
