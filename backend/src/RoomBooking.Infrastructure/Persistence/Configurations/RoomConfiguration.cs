using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Infrastructure.Persistence.Configurations;

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(r => r.Name).IsUnique();

        builder.HasData(
            new Room { Id = 1, Name = "Nile", Capacity = 4, Floor = 1 },
            new Room { Id = 2, Name = "Pyramids", Capacity = 8, Floor = 1 },
            new Room { Id = 3, Name = "Luxor", Capacity = 12, Floor = 2 },
            new Room { Id = 4, Name = "Aswan", Capacity = 6, Floor = 2 },
            new Room { Id = 5, Name = "Alexandria Boardroom", Capacity = 20, Floor = 3 });
    }
}
