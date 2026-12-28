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
        public DbSet<ProductSize> ProductSizes => Set<ProductSize>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<OrderDispatchItem> OrderDispatchQueue => Set<OrderDispatchItem>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<ProductReport> ProductReports => Set<ProductReport>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
                entity.HasIndex(o => o.UserId);
                entity.OwnsOne(o => o.ShippingAddress, address =>
                {
                    address.Property(a => a.ZipCode).HasMaxLength(8);
                    address.Property(a => a.Street).HasMaxLength(200);
                    address.Property(a => a.Number).HasMaxLength(20);
                    address.Property(a => a.Complement).HasMaxLength(120);
                    address.Property(a => a.Neighborhood).HasMaxLength(120);
                    address.Property(a => a.City).HasMaxLength(120);
                    address.Property(a => a.State).HasMaxLength(2);
                });
                entity.HasMany(o => o.Items)
                    .WithOne()
                    .HasForeignKey(i => i.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
                entity.Property(i => i.Subtotal).HasPrecision(18, 2);
                entity.Property(i => i.Size).HasMaxLength(20);
                entity.HasIndex(i => i.OrderId);
                entity.HasIndex(i => i.ProductId);
                entity.HasIndex(i => i.ProductSizeId);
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

            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasIndex(p => new { p.OwnerId, p.CreatedAt });
                entity.HasMany(p => p.Sizes)
                    .WithOne()
                    .HasForeignKey(s => s.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProductSize>(entity =>
            {
                entity.Property(s => s.Size).HasMaxLength(20);
                entity.HasIndex(s => new { s.ProductId, s.Size }).IsUnique();
            });

            modelBuilder.Entity<ProductReport>(entity =>
            {
                entity.Property(r => r.ProductTitleSnapshot).HasMaxLength(120);
                entity.Property(r => r.Details).HasMaxLength(500);
                entity.HasIndex(r => new { r.ProductId, r.ReporterUserId })
                    .IsUnique()
                    .HasFilter("\"Status\" = 0");
                entity.HasIndex(r => new { r.Status, r.CreatedAt });
            });
        }
    }
}