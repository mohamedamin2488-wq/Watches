using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using Watches.Models;
using Watches.Models;

namespace Watches.Data
{
    public class StoreDbContext : IdentityDbContext<IdentityUser>
    {
        public StoreDbContext(DbContextOptions<StoreDbContext> options)
            : base(options)
        {
        }

        public DbSet<CustomerInfo> CustomersInfo { get; set; }

        public DbSet<SalesInvoice> SalesInvoice { get; set; }

        public DbSet<CategoryInfo> CategoryInfo { get; set; }

        public DbSet<ItemsInfo> ItemsInfo { get; set; }

        public DbSet<ItemImages> ItemImages { get; set; }

        public DbSet<SalesItemBridge> SalesItemBridge { get; set; }
        public DbSet<Slider> Sliders { get; set; }

        public DbSet<ContactMessage> ContactMessages { get; set; }

        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Fast lookup of a conversation between two users
            builder.Entity<ChatMessage>()
                .HasIndex(m => new { m.SenderId, m.ReceiverId, m.SentAt });

            builder.Entity<ContactMessage>()
                .HasIndex(m => new { m.IsDeleted, m.CreatedAt });
        }
    }
}