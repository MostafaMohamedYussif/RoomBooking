using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomBooking.Domain;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(BookingPolicy.TitleMaxLength);

        builder.Property(b => b.BookedBy)
            .IsRequired()
            .HasMaxLength(BookingPolicy.BookedByMaxLength);

        builder.Property(b => b.CancelTokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasOne(b => b.Room)
            .WithMany(r => r.Bookings)
            .HasForeignKey(b => b.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        // Every schedule lookup and overlap check filters by room and start time.
        builder.HasIndex(b => new { b.RoomId, b.StartTime });
    }
}
