using Neo4j.Driver;
using System.Globalization;

/// <summary>Maps the SQL types used by the graph schema to Neo4j property values.</summary>
public static class Neo4jValueMapper
{
    public static object ConvertValue(string table, string column, object value)
    {
        return value switch
        {
            DateTime date when (table, column) == ("User", "Birthday")
                => new LocalDate(date),
            DateOnly date => new LocalDate(date.Year, date.Month, date.Day),
            DateTime date when (table, column) is ("User", "CreatedAt")
                or ("Friendship", "StartDate") or ("Invite", "SendDate")
                or ("EarnedAchievement", "EarnedAt") or ("ReviewAudit", "ChangedAtUtc")
                => new ZonedDateTime(new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc))),
            DateTime date => new LocalDateTime(date),
            DateTimeOffset date => new ZonedDateTime(date),
            byte or short or int or long => Convert.ToInt64(value, CultureInfo.InvariantCulture),
            bool or string => value,
            _ => throw new InvalidOperationException($"Unsupported graph property type: {table}.{column} ({value.GetType().Name}).")
        };
    }

    public static object RequiredValue(Dictionary<string, object?> row, string column)
    {
        if (!row.TryGetValue(column, out object? value) || value is null)
            throw new InvalidOperationException($"Missing required SQL value: {column}.");
        return value;
    }

    public static long ReadId(Dictionary<string, object?> row, string column)
        => Convert.ToInt64(RequiredValue(row, column), CultureInfo.InvariantCulture);

    public static string PairKey(long first, long second)
        => FormattableString.Invariant($"{first}:{second}");
}