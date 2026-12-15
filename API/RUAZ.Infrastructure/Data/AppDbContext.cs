using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RUAZ.Domain.Entities;

namespace RUAZ.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<User> Users => Set<User>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<OrderDispatchItem> OrderDispatchQueue => Set<OrderDispatchItem>();
        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
                entity.HasIndex(o => o.UserId);
                entity.HasMany(o => o.Items)
                    .WithOne()
                    .HasForeignKey(i => i.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
                entity.Property(i => i.Subtotal).HasPrecision(18, 2);
                entity.HasIndex(i => i.OrderId);
                entity.HasIndex(i => i.ProductId);
            });

            modelBuilder.Entity<OrderDispatchItem>(entity =>
            {
                entity.ToTable("OrderDispatchQueue");
                entity.Property(d => d.LastError).HasMaxLength(1000);
                entity.HasIndex(d => d.OrderId);
                entity.HasIndex(d => d.NextAttemptAt)
                    .HasFilter("\"Status\" = 0");
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.Property(n => n.Title).HasMaxLength(200);
                entity.Property(n => n.Message).HasMaxLength(1000);
                entity.HasIndex(n => new { n.OrderId, n.RecipientUserId }).IsUnique();
                entity.HasIndex(n => new { n.RecipientUserId, n.IsRead, n.CreatedAt });
            });
        }
    }
}