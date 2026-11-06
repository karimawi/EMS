using Ems.Domain.Hotels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class HotelConfiguration : IEntityTypeConfiguration<Hotel>
{
    public void Configure(EntityTypeBuilder<Hotel> builder)
    {
        builder.ToTable("Hotels", table => table.HasCheckConstraint(
            "CK_Hotels_StarRating", $"[StarRating] BETWEEN {Hotel.MinStarRating} AND {Hotel.MaxStarRating}"));

        builder.Property(hotel => hotel.Name).HasMaxLength(Hotel.NameMaxLength);
        builder.Property(hotel => hotel.City).HasMaxLength(Hotel.CityMaxLength);
        builder.Property(hotel => hotel.Address).HasMaxLength(Hotel.AddressMaxLength);
        builder.Property(hotel => hotel.Phone).HasMaxLength(Hotel.PhoneMaxLength).IsUnicode(false);
        builder.Property(hotel => hotel.Email).HasMaxLength(Hotel.EmailMaxLength);

        builder.MapWebsiteAndIcons();
        builder.HasIndex(hotel => hotel.Name).IsUnique();

        builder.HasMany(hotel => hotel.Rooms)
            .WithOne(room => room.Hotel)
            .HasForeignKey(room => room.HotelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
