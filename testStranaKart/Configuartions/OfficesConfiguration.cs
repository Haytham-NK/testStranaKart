using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using testStranaKart.Models;

namespace testStranaKart.Configuartions;

public class OfficeConfiguration : IEntityTypeConfiguration<Office>
{
    public void Configure(EntityTypeBuilder<Office> builder)
    {
        builder.ToTable("offices");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .HasMaxLength(50);

        builder.Property(x => x.Uuid)
            .HasMaxLength(100);

        builder.Property(x => x.CountryCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(x => x.AddressRegion)
            .HasMaxLength(200);

        builder.Property(x => x.AddressCity)
            .HasMaxLength(200);

        builder.Property(x => x.AddressStreet)
            .HasMaxLength(300);

        builder.Property(x => x.AddressHouseNumber)
            .HasMaxLength(50);

        builder.Property(x => x.AddressApartment)
            .HasMaxLength(50);

        builder.Property(x => x.WorkTime)
            .HasMaxLength(1000);

        builder.HasIndex(x => new { x.AddressCity, x.AddressRegion });
        builder.HasIndex(x => x.CityCode);
        builder.HasIndex(x => x.Code);

        builder.HasMany(x => x.Phones)
            .WithOne(x => x.Office)
            .HasForeignKey(x => x.OfficeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsOne(x => x.Coordinates, navigationBuilder =>
        {
            navigationBuilder.Property(x => x.Latitude)
                .HasColumnName("Latitude");

            navigationBuilder.Property(x => x.Longitude)
                .HasColumnName("Longitude");
        });
    }
}