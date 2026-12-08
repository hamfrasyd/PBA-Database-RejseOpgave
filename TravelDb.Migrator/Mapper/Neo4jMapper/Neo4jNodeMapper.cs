using Neo4j.Driver;
using TravelDb.Migrator.Models;

/// <summary>Creates only explicitly modeled graph nodes and their properties.</summary>
public static class Neo4jNodeMapper
{
    private record NodeMapping(string Label, string[] Required, string[] Optional);

    private static readonly NodeMapping[] Mappings =
    [
        new("Continent", ["Name"], []),
        new("Country", ["Name"], []),
        new("City", ["Name"], []),
        new("Activity", ["Name"], ["Description"]),
        new("Trip", ["IsCompleted"], ["StartDate", "EndDate", "ExperienceNotes", "PlanNotes"]),
        new("User", ["FirstName", "LastName", "Birthday", "IsPrivate", "CreatedAt"], []),
        new("Review", ["Content", "Stars"], []),
        new("Post", ["Content"], []),
        new("Achievement", ["Name", "Description"], []),
        new("Invite", ["SendDate"], ["IsAccepted"]),
        new("Group", ["Name"], ["Description"]),
        new("ReviewAudit", ["ReviewId", "ActionName", "ChangedAtUtc", "LoginName"], ["OldStars", "NewStars"])
    ];

    /// <summary>Creates the nodes in the caller's migration transaction.</summary>
    public static async Task<long> MigrateAsync(IAsyncTransaction transaction, SqlSnapshot snapshot)
    {
        long expectedTotal = 0;
        foreach (NodeMapping mapping in Mappings)
        {
            string label = mapping.Label;
            var rows = snapshot.GetRows("dbo." + label);
            expectedTotal += rows.Count;

            // Labels are fixed by the mapping, not by external input.
            string query = "UNWIND $rows AS row " +
                $"MERGE (n:`{label}` {{id: row.id}}) " +
                "SET n = row.properties " +
                "WITH n, row WHERE properties(n) = row.properties " +
                "RETURN count(n) AS total";

            foreach (var batch in rows.Chunk(500))
            {
                var data = batch.Select(row => new
                {
                    id = Neo4jValueMapper.ReadId(row, "Id"),
                    properties = MapProperties(row, mapping)
                }).ToList();

                await CheckCountAsync(transaction, query, new { rows = data }, data.Count, label);
            }
        }
        return expectedTotal;
    }

    private static Dictionary<string, object> MapProperties(Dictionary<string, object?> row, NodeMapping mapping)
    {
        Dictionary<string, object> properties = new()
        {
            ["id"] = Neo4jValueMapper.ReadId(row, "Id")
        };
        foreach (string column in mapping.Required)
        {
            properties[column] = Neo4jValueMapper.ConvertValue(mapping.Label, column,
                Neo4jValueMapper.RequiredValue(row, column));
        }
        foreach (string column in mapping.Optional)
        {
            if (!row.TryGetValue(column, out object? value))
                throw new InvalidOperationException($"Missing SQL column: {mapping.Label}.{column}.");
            if (value is not null)
                properties[column] = Neo4jValueMapper.ConvertValue(mapping.Label, column, value);
        }

        // SQL has a filtered unique index for pending invites (Trip, Receiver).
        // Missing IsAccepted is pending; false is rejected and must not be discarded.
        if (mapping.Label == "Invite" && row["IsAccepted"] is null)
        {
            properties["pendingKey"] = Neo4jValueMapper.PairKey(
                Neo4jValueMapper.ReadId(row, "Trip_Id"),
                Neo4jValueMapper.ReadId(row, "Receiver_Id"));
        }
        return properties;
    }

    internal static async Task CheckCountAsync(IAsyncTransaction transaction,
        string query, object parameters, long expected, string description)
    {
        IResultCursor cursor = await transaction.RunAsync(query, parameters);
        IRecord record = await cursor.SingleAsync();
        long actual = record["total"].As<long>();
        await cursor.ConsumeAsync();
        if (actual != expected)
            throw new InvalidOperationException($"{description}: expected {expected}, found {actual}.");
    }
}