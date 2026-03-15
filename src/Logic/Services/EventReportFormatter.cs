using System.Globalization;
using System.Text;
using Telegram.Bot.Types;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Builds rich textual poll report including percentages and voter names.
/// </summary>
public sealed class EventReportFormatter : IEventReportFormatter
{
    /// <inheritdoc />
    public string Build(Event eventEntity, Poll poll, IReadOnlyCollection<PollVote> pollVotes)
    {
        var optionEntries = poll.Options
            .Select((option, index) => new
            {
                Option = option,
                OptionIndex = index
            })
            .OrderByDescending(x => x.Option.VoterCount)
            .ToList();

        var totalVotes = optionEntries.Sum(x => x.Option.VoterCount);
        var voteGroupsByOption = pollVotes
            .GroupBy(x => x.OptionIndex)
            .ToDictionary(x => x.Key, x => x.ToList());

        var builder = new StringBuilder();
        builder.AppendLine("Итоги опроса");
        builder.AppendLine($"Вопрос: {poll.Question}");
        builder.AppendLine($"Период (UTC): {eventEntity.PollStartDate:dd.MM.yyyy HH:mm} - {eventEntity.PollEndDate:dd.MM.yyyy HH:mm}");
        builder.AppendLine($"Всего голосов: {totalVotes}");
        builder.AppendLine();

        if (optionEntries.Count == 0)
        {
            builder.AppendLine("Нет вариантов ответа.");
            return builder.ToString();
        }

        var rank = 1;
        foreach (var entry in optionEntries)
        {
            var percent = totalVotes == 0
                ? 0
                : (double)entry.Option.VoterCount / totalVotes * 100;

            var usernames = voteGroupsByOption.TryGetValue(entry.OptionIndex, out var votesForOption)
                ? votesForOption
                    .Select(FormatVoter)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList()
                : new List<string>();

            var votersJoined = usernames.Count > 0
                ? string.Join(" | ", usernames)
                : "-";

            builder.AppendLine($"{rank}. {entry.Option.Text} - {entry.Option.VoterCount} ({percent.ToString("0.##", CultureInfo.InvariantCulture)}%)");
            builder.AppendLine($"   Проголосовали: {votersJoined}");
            rank++;
        }

        return builder.ToString();
    }

    private static string FormatVoter(PollVote vote)
    {
        if (!string.IsNullOrWhiteSpace(vote.VoterUsername))
        {
            return $"@{vote.VoterUsername}";
        }

        if (!string.IsNullOrWhiteSpace(vote.VoterDisplayName))
        {
            return vote.VoterDisplayName;
        }

        return $"id:{vote.VoterTelegramId}";
    }
}
