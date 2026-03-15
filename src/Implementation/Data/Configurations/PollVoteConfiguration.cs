using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Data.Configurations;

public sealed class PollVoteConfiguration : IEntityTypeConfiguration<PollVote>
{
    public void Configure(EntityTypeBuilder<PollVote> entity)
    {
        entity.HasKey(x => x.Id);

        entity.Property(x => x.PollId)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.VoterUsername)
            .HasMaxLength(255);

        entity.Property(x => x.VoterDisplayName)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.RecordedAt)
            .IsRequired();

        entity.HasIndex(x => x.EventId);
        entity.HasIndex(x => x.PollId);
        entity.HasIndex(x => new { x.EventId, x.VoterTelegramId, x.OptionIndex })
            .IsUnique();

        entity.HasOne<Event>()
            .WithMany()
            .HasForeignKey(x => x.EventId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
