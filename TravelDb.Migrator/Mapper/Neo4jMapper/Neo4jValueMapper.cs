using Neo4j.Driver;
using System.Globalization;

/// <summary>
/// Converts SQL values into supported Neo4j property values.
/// </summary>
public static class Neo4jValueMapper
{
    /// <summary>
    /// Converts a SQL column value to a Neo4j value.
    /// </summary>
    public static object ConvertValue(string column, object value)
    {
        return value switch
        {
            DateTime date when column == "Birthday" => new LocalDate(date),

            DateTime date when column is "EarnedAt" or "ChangedAtUtc" => new ZonedDateTime( new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc))),

            DateTime date => new LocalDateTime(date),

            DateTimeOffset date => new ZonedDateTime(date),

            decimal number => number.ToString(CultureInfo.InvariantCulture),

            Guid guid => guid.ToString(),

            byte[] bytes => Convert.ToBase64String(bytes),

            TimeSpan time => time.ToString(),

            _ => value
        };
    }
}