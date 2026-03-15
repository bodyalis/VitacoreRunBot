using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Data.Configurations;

public sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> entity)
    {
        entity.HasKey(x => x.Id);

        entity.Property(x => x.Question)
            .IsRequired();

        entity.Property(x => x.Options)
            .HasColumnType("jsonb")
            .HasConversion(JsonListValueConverters.StringListConverter)
            .Metadata.SetValueComparer(JsonListValueConverters.StringListComparer);

        entity.Property(x => x.PendingReminders)
            .HasColumnType("jsonb")
            .HasConversion(JsonListValueConverters.DateTimeListConverter)
            .Metadata.SetValueComparer(JsonListValueConverters.DateTimeListComparer);

        entity.Property(x => x.Status)
            .HasConversion<string>()
            .IsRequired();

        entity.Property(x => x.PublishedPollId)
            .HasMaxLength(255);

        entity.Property(x => x.PollType)
            .HasMaxLength(32)
            .IsRequired();

        entity.HasIndex(x => x.Status);
        entity.HasIndex(x => x.PollStartDate);
        entity.HasIndex(x => x.PollEndDate);
        entity.HasIndex(x => x.PublishedPollId);
    }
}
