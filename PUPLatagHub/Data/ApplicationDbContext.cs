using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Models;

namespace PUPLatagHub.Data
{
    // Inheriting from IdentityDbContext<ApplicationUser> automatically includes
    // all ASP.NET security tables (AspNetUsers, AspNetRoles, etc.) alongside your custom tables.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Each DbSet<T> tells EF Core to create a table in MS SQL Server
        public DbSet<CampusEvent> CampusEvents { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<PreOrder> PreOrders { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<OrderMessage> OrderMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Must run first so Identity configures its primary keys properly
            base.OnModelCreating(builder);

            // 1. Database-level Unique Constraint: prevents duplicate PUP Student Numbers
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.StudentNumber)
                .IsUnique();

            // 2. Prevent MS SQL Server "multiple cascade paths" errors on PreOrders
            builder.Entity<PreOrder>()
                .HasOne(po => po.Buyer)
                .WithMany()
                .HasForeignKey(po => po.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            // 3. Prevent MS SQL Server "multiple cascade paths" errors on Reviews
            builder.Entity<Review>()
                .HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4. Delete linked ProductImages automatically when their Product is deleted
            builder.Entity<ProductImage>()
                .HasOne(pi => pi.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(pi => pi.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // 5. Delete chat messages automatically if their PreOrder is removed
            builder.Entity<OrderMessage>()
                .HasOne(m => m.PreOrder)
                .WithMany()
                .HasForeignKey(m => m.PreOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // 6. Prevent MS SQL Server "multiple cascade paths" errors on OrderMessages
            builder.Entity<OrderMessage>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}