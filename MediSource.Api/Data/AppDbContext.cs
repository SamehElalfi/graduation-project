using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MediSource.Api.Models;

namespace MediSource.Api.Data;

public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product>  Products   => Set<Product>();
    public DbSet<Resource> Resources  => Set<Resource>();
    public DbSet<Order>    Orders     => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Message>  Messages   => Set<Message>();
    public DbSet<Rating>   Ratings    => Set<Rating>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>()
               .Property(u => u.Role)
               .HasConversion<string>();

        builder.Entity<Category>()
               .HasIndex(c => c.Name)
               .IsUnique();

        builder.Entity<Message>()
               .HasOne(m => m.Sender)
               .WithMany()
               .HasForeignKey(m => m.SenderId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
               .HasOne(m => m.Receiver)
               .WithMany()
               .HasForeignKey(m => m.ReceiverId)
               .OnDelete(DeleteBehavior.Restrict);

        // One rating per buyer per product
        builder.Entity<Rating>()
               .HasIndex(r => new { r.ReviewerId, r.ProductId })
               .IsUnique();

        builder.Entity<Rating>()
               .HasOne(r => r.Reviewer)
               .WithMany()
               .HasForeignKey(r => r.ReviewerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Rating>()
               .HasOne(r => r.Seller)
               .WithMany()
               .HasForeignKey(r => r.SellerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Rating>()
               .HasOne(r => r.Product)
               .WithMany(p => p.Ratings)
               .HasForeignKey(r => r.ProductId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Product>()
               .HasQueryFilter(p => !p.IsDeleted);
    }
}
