using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Data.Configurations;

public sealed class AdminConfiguration : IEntityTypeConfiguration<Admin>
{
    public void Configure(EntityTypeBuilder<Admin> entity)
    {
        entity.HasKey(x => x.TelegramId);

        entity.Property(x => x.TelegramId)
            .ValueGeneratedNever();

        entity.Property(x => x.Username)
            .HasMaxLength(255);

        entity.Property(x => x.UsernameNormalized)
            .HasMaxLength(255);

        entity.Property(x => x.AddedAt)
            .IsRequired();

        entity.HasIndex(x => x.UsernameNormalized);
    }
}
