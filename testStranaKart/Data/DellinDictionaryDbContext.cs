using Microsoft.EntityFrameworkCore;
using testStranaKart.Models;

namespace testStranaKart.Data;

public class DellinDictionaryDbContext : DbContext
{
    public DellinDictionaryDbContext(DbContextOptions<DellinDictionaryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Office> Offices => Set<Office>();
    public DbSet<Phone> Phones => Set<Phone>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DellinDictionaryDbContext).Assembly);

        modelBuilder.Entity<Office>()
            .HasIndex(x => new { x.AddressCity, x.AddressRegion });

        modelBuilder.Entity<Office>()
            .HasIndex(x => x.CityCode);

        modelBuilder.Entity<Office>()
            .HasIndex(x => x.Code);

        modelBuilder.Entity<Phone>()
            .HasIndex(x => x.OfficeId);
    }
}