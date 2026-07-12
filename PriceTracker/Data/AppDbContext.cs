using Microsoft.EntityFrameworkCore;
using PriceTracker.Models.Entities;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace PriceTracker.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Apartment> Apartments => Set<Apartment>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<PriceHistory> PriceHistory => Set<PriceHistory>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Apartment>()
            .HasIndex(a => a.Url)
            .IsUnique();

        modelBuilder.Entity<Subscription>()
            .HasIndex(s => new { s.ApartmentId, s.Email })
            .IsUnique();

        modelBuilder.Entity<Subscription>()
            .HasOne(s => s.Apartment)
            .WithMany(a => a.Subscriptions)
            .HasForeignKey(s => s.ApartmentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PriceHistory>();
    }
}

