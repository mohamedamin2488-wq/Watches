using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Watches.Models;

namespace Watches.Areas.Admin.ViewModels
{
    // ---------- shared ----------
    public class PagerModel
    {
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int Total { get; set; }
        public int PageSize { get; set; } = AdminUi.PageSize;
        public Dictionary<string, string?> Route { get; set; } = new();

        public int From => Total == 0 ? 0 : (Page - 1) * PageSize + 1;
        public int To => Math.Min(Page * PageSize, Total);

        public static PagerModel Create(int total, int page, Dictionary<string, string?> route)
        {
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminUi.PageSize));
            return new PagerModel
            {
                Total = total,
                TotalPages = pages,
                Page = Math.Clamp(page, 1, pages),
                Route = route
            };
        }
    }

    // ---------- products ----------
    public class ProductListViewModel
    {
        public string? Q { get; set; }
        public int? Category { get; set; }
        public string? Stock { get; set; }   // low | out | in
        public string Sort { get; set; } = "newest";
        public List<ProductRow> Rows { get; set; } = new();
        public List<CategoryInfo> Categories { get; set; } = new();
        public PagerModel Pager { get; set; } = new();

        public int AllCount { get; set; }
        public int LowCount { get; set; }
        public int OutCount { get; set; }
        public int StockUnits { get; set; }
        public decimal StockValue { get; set; }
    }

    public class ProductRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal Price { get; set; }
        public int Qty { get; set; }
        public string? Image { get; set; }
        public int ImageCount { get; set; }
        public int Sold { get; set; }
    }

    public class ProductFormViewModel
    {
        public ItemsInfo Item { get; set; } = new();
        public List<ItemImages> Images { get; set; } = new();
        public SelectList? Categories { get; set; }
        public int Sold { get; set; }
        public bool IsNew => Item.ItemId == 0;
    }

    public class ProductDeleteViewModel
    {
        public ItemsInfo Item { get; set; } = new();
        public int ImageCount { get; set; }
        public int Sold { get; set; }
        public int Orders { get; set; }
        public string? Image { get; set; }
    }

    // ---------- categories ----------
    public class CategoryRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Products { get; set; }
        public int Units { get; set; }
        public string? Image { get; set; }
    }

    public class CategoryFormViewModel
    {
        public CategoryInfo Category { get; set; } = new();
        public int Products { get; set; }
        public List<ItemsInfo> SampleProducts { get; set; } = new();
        public bool IsNew => Category.CategoryId == 0;
    }

    // ---------- customers ----------
    public class CustomerListViewModel
    {
        public string? Q { get; set; }
        public string? Filter { get; set; } // buyers | none
        public List<CustomerRow> Rows { get; set; } = new();
        public PagerModel Pager { get; set; } = new();
        public int AllCount { get; set; }
        public int BuyersCount { get; set; }
        public int NewThisMonth { get; set; }
    }

    public class CustomerRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Address { get; set; } = "";
        public int Orders { get; set; }
        public decimal Spent { get; set; }
        public DateTime? LastOrder { get; set; }
    }

    public class CustomerFormViewModel
    {
        public CustomerInfo Customer { get; set; } = new();
        public List<OrderRow> Orders { get; set; } = new();
        public decimal Spent => Orders.Sum(o => o.Total);
        public bool IsNew => Customer.CustomerId == 0;
    }

    // ---------- orders ----------
    public class OrderListViewModel
    {
        public string? Q { get; set; }
        public string? Status { get; set; } // pending | scheduled | delivered
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public List<OrderRow> Rows { get; set; } = new();
        public PagerModel Pager { get; set; } = new();

        public int AllCount { get; set; }
        public int PendingCount { get; set; }
        public int ScheduledCount { get; set; }
        public int DeliveredCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal ShownRevenue { get; set; }
    }

    public class OrderRow
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string Customer { get; set; } = "";
        public string? Phone { get; set; }
        public DateTime Date { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public int Units { get; set; }
        public decimal Total { get; set; }
        public string Notes { get; set; } = "";
        public bool Online => Notes.StartsWith("Online order", StringComparison.OrdinalIgnoreCase);
    }

    public class OrderLine
    {
        public int ItemId { get; set; }
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public int Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total => UnitPrice * Qty;
        public int InStock { get; set; }
    }

    public class OrderDetailsViewModel
    {
        public SalesInvoice Order { get; set; } = new();
        public List<OrderLine> Lines { get; set; } = new();
        public List<ItemsInfo> Products { get; set; } = new();
        public int Units => Lines.Sum(l => l.Qty);
        public decimal Total => Lines.Sum(l => l.Total);
        public int CustomerOrders { get; set; }
    }

    public class OrderFormViewModel
    {
        public SalesInvoice Order { get; set; } = new();
        public SelectList? Customers { get; set; }
        public bool IsNew => Order.SalesInvoiceId == 0;
        public int Units { get; set; }
        public decimal Total { get; set; }
    }

    public class OrderDeleteViewModel
    {
        public SalesInvoice Order { get; set; } = new();
        public List<OrderLine> Lines { get; set; } = new();
        public decimal Total => Lines.Sum(l => l.Total);
        public int Units => Lines.Sum(l => l.Qty);
    }

    // ---------- slider ----------
    public class SlideFormViewModel
    {
        public int SliderId { get; set; }

        [MaxLength(160, ErrorMessage = "Keep the text under 160 characters")]
        [Display(Name = "Headline")]
        public string? Description { get; set; }

        public string? CurrentImage { get; set; }
        public bool IsNew => SliderId == 0;
    }

    // ---------- users ----------
    public class UserRow
    {
        public string Id { get; set; } = "";
        public string UserName { get; set; } = "";
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public List<string> Roles { get; set; } = new();
        public bool IsMe { get; set; }
        public bool Locked { get; set; }
        public bool IsAdmin => Roles.Contains("Admin");
    }
}
