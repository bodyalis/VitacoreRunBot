using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Data.Configurations;

public sealed class BotSettingConfiguration : IEntityTypeConfiguration<BotSetting>
{
    public void Configure(EntityTypeBuilder<BotSetting> entity)
    {
        entity.HasKey(x => x.Key);

        entity.Property(x => x.Key)
            .HasMaxLength(128);

        entity.Property(x => x.Value)
            .IsRequired();

        entity.Property(x => x.UpdatedAt)
            .IsRequired();
    }
}
