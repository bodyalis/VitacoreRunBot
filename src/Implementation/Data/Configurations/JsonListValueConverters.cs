using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace VitacoreRunBot.Data.Configurations;

internal static class JsonListValueConverters
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static readonly ValueConverter<List<string>, string> StringListConverter = CreateJsonListConverter<string>();
    public static readonly ValueComparer<List<string>> StringListComparer = CreateListComparer<string>();
    public static readonly ValueConverter<List<DateTime>, string> DateTimeListConverter = CreateJsonListConverter<DateTime>();
    public static readonly ValueComparer<List<DateTime>> DateTimeListComparer = CreateListComparer<DateTime>();

    private static ValueConverter<List<T>, string> CreateJsonListConverter<T>()
    {
        return new ValueConverter<List<T>, string>(
            value => SerializeList(value),
            value => DeserializeList<T>(value));
    }

    private static ValueComparer<List<T>> CreateListComparer<T>()
    {
        return new ValueComparer<List<T>>(
            (left, right) => AreListsEqual(left, right),
            value => GetListHashCode(value),
            value => CloneList(value));
    }

    private static string SerializeList<T>(List<T>? value)
    {
        return JsonSerializer.Serialize(value ?? new List<T>(), SerializerOptions);
    }

    private static List<T> DeserializeList<T>(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new List<T>();
        }

        return JsonSerializer.Deserialize<List<T>>(value, SerializerOptions) ?? new List<T>();
    }

    private static bool AreListsEqual<T>(List<T>? left, List<T>? right)
    {
        return ReferenceEquals(left, right) ||
               (left is not null && right is not null && left.SequenceEqual(right));
    }

    private static int GetListHashCode<T>(List<T>? value)
    {
        return value is null ? 0 : ComputeHashCode(value);
    }

    private static List<T> CloneList<T>(List<T>? value)
    {
        return value is null ? new List<T>() : value.ToList();
    }

    private static int ComputeHashCode<T>(IEnumerable<T> values)
    {
        var hash = new HashCode();
        foreach (var value in values)
        {
            hash.Add(value);
        }

        return hash.ToHashCode();
    }
}
