using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Data.Configurations;

public sealed class BotUserConfiguration : IEntityTypeConfiguration<BotUser>
{
    public void Configure(EntityTypeBuilder<BotUser> entity)
    {
        entity.HasKey(x => x.TelegramId);

        entity.Property(x => x.TelegramId)
            .ValueGeneratedNever();

        entity.Property(x => x.Username)
            .HasMaxLength(255);

        entity.Property(x => x.UsernameNormalized)
            .HasMaxLength(255);

        entity.Property(x => x.UpdatedAt)
            .IsRequired();

        entity.HasIndex(x => x.UsernameNormalized);
    }
}
