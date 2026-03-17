using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace PerfumeStore.Models;

public class PerfumeStoreContext : IdentityDbContext<IdentityUser>
{
    public PerfumeStoreContext(DbContextOptions<PerfumeStoreContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Brand> Brands { get; set; }
    public virtual DbSet<Category> Categories { get; set; }
    public virtual DbSet<Perfume> Perfumes { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }
    public virtual DbSet<Order> Orders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Perfume>(entity =>
        {
            entity.HasOne(d => d.Brand).WithMany(p => p.Perfumes)
                .HasForeignKey(d => d.BrandId);

            entity.HasOne(d => d.Category).WithMany(p => p.Perfumes)
                .HasForeignKey(d => d.CategoryId);
        });
    }
}