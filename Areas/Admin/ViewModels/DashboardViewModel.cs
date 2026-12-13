namespace Watches.Areas.Admin.ViewModels
{
    public class DashboardViewModel
    {
        public string UserName { get; set; } = "";
        public DateTime Now { get; set; }

        // KPI cards: this month so far, and the same days of last month
        public decimal Revenue { get; set; }
        public decimal RevenueMonth { get; set; }
        public decimal RevenuePrevPeriod { get; set; }
        public int OrdersCount { get; set; }
        public int OrdersMonth { get; set; }
        public int OrdersPrevPeriod { get; set; }
        public decimal AvgOrderMonth => OrdersMonth == 0 ? 0 : RevenueMonth / OrdersMonth;
        public decimal AvgOrderPrev => OrdersPrevPeriod == 0 ? 0 : RevenuePrevPeriod / OrdersPrevPeriod;
        public decimal AvgOrderAll => OrdersCount == 0 ? 0 : Revenue / OrdersCount;
        public int CustomersCount { get; set; }
        public int NewCustomersMonth { get; set; }

        // Needs attention
        public int PendingOrders { get; set; }
        public int ScheduledOrders { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int NoImageCount { get; set; }
        public int UnreadMessages { get; set; }

        // Catalog
        public int ProductsCount { get; set; }
        public int StockUnits { get; set; }
        public decimal StockValue { get; set; }

        // Charts
        public List<ChartPoint> Daily { get; set; } = new();   // last 30 days
        public List<ChartPoint> Monthly { get; set; } = new(); // last 12 months
        public List<ChartPoint> CategorySales { get; set; } = new();

        // Lists
        public List<RecentOrderRow> RecentOrders { get; set; } = new();
        public List<TopProductRow> TopProducts { get; set; } = new();
        public List<StockRow> LowStock { get; set; } = new();
        public List<Watches.Models.ContactMessage> LatestMessages { get; set; } = new();
    }

    public class ChartPoint
    {
        public string Label { get; set; } = "";
        public decimal Value { get; set; }
        public int Count { get; set; }
    }

    public class RecentOrderRow
    {
        public int Id { get; set; }
        public string Customer { get; set; } = "";
        public DateTime Date { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public int ItemsCount { get; set; }
        public decimal Total { get; set; }
        public bool Online { get; set; }
    }

    public class TopProductRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public int Units { get; set; }
        public decimal Revenue { get; set; }
    }

    public class StockRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public int Qty { get; set; }
        public decimal Price { get; set; }
    }
}
