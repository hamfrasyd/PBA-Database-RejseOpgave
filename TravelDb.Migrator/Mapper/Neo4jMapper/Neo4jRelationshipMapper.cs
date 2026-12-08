using Neo4j.Driver;
using TravelDb.Migrator.Models;

/// <summary>Creates explicit graph relationships, preserving their own properties.</summary>
public static class Neo4jRelationshipMapper
{
    private record Relation(string Table, string FromLabel, string FromColumn,
        string ToLabel, string ToColumn, string Type, string[]? PropertyColumns = null);

    private static readonly Relation[] Mappings =
    [
        new("TripParticipant", "User", "User_Id", "Trip", "Trip_Id", "Participates_In"),
        new("GroupMembership", "User", "User_Id", "Group", "Group_Id", "Member_Of"),
        new("GroupTrip", "Group", "Group_Id", "Trip", "Trip_Id", "Organizes"),
        new("TripStop", "Trip", "Trip_Id", "City", "City_Id", "Has_Stops"),
        new("TripActivity", "Trip", "Trip_Id", "Activity", "Activity_Id", "Includes_Activity"),
        new("Friendship", "User", "UserA_Id", "User", "UserB_Id", "Friend_With", ["Id", "StartDate"]),
        new("Country", "Country", "Id", "Continent", "Continent_Id", "In_Continent"),
        new("City", "City", "Id", "Country", "Country_Id", "In_Country"),
        new("Activity", "Activity", "Id", "City", "City_Id", "Takes_Place_In"),
        new("User", "User", "Id", "City", "City_Id", "Lives_In"),
        new("Post", "User", "User_Id", "Post", "Id", "Wrote"),
        new("Review", "User", "User_Id", "Review", "Id", "Wrote"),
        new("Review", "Review", "Id", "Trip", "Trip_Id", "Reviews"),
        new("EarnedAchievement", "User", "User_Id", "Achievement", "Achievement_Id", "Earned", ["EarnedAt"]),
        new("Invite", "User", "Sender_Id", "Invite", "Id", "Sent"),
        new("Invite", "Invite", "Id", "User", "Receiver_Id", "Received_By"),
        new("Invite", "Invite", "Id", "Trip", "Trip_Id", "For_Trip")
    ];

    /// <summary>Creates links in the caller's migration transaction.</summary>
    public static async Task<long> MigrateAsync(IAsyncTransaction transaction, SqlSnapshot snapshot)
    {
        long expectedTotal = 0;
        foreach (Relation mapping in Mappings)
        {
            var rows = snapshot.GetRows("dbo." + mapping.Table);
            expectedTotal += rows.Count;
            string query = "UNWIND $rows AS row " +
                $"MATCH (a:`{mapping.FromLabel}` {{id: row.fromId}}) " +
                $"MATCH (b:`{mapping.ToLabel}` {{id: row.toId}}) " +
                $"MERGE (a)-[r:`{mapping.Type}`]->(b) " +
                "SET r = row.properties " +
                "WITH r, row WHERE properties(r) = row.properties " +
                "RETURN count(r) AS total";

            foreach (var batch in rows.Chunk(500))
            {
                // All endpoints are NOT NULL in the actual SQL schema.
                // Fail rather than silently dropping invalid foreign keys.
                var data = batch.Select(row =>
                {
                    long fromId = Neo4jValueMapper.ReadId(row, mapping.FromColumn);
                    long toId = Neo4jValueMapper.ReadId(row, mapping.ToColumn);
                    return new { fromId, toId, properties = MapProperties(row, mapping, fromId, toId) };
                }).ToList();
                await Neo4jNodeMapper.CheckCountAsync(transaction, query,
                    new { rows = data }, data.Count, $"{mapping.FromLabel}-{mapping.Type}-{mapping.ToLabel}");
            }
        }
        return expectedTotal;
    }

    private static Dictionary<string, object> MapProperties(Dictionary<string, object?> row,
        Relation mapping, long fromId, long toId)
    {
        Dictionary<string, object> properties = new();
        foreach (string column in mapping.PropertyColumns ?? [])
        {
            string name = column == "Id" ? "id" : column;
            properties[name] = Neo4jValueMapper.ConvertValue(mapping.Table, column,
                Neo4jValueMapper.RequiredValue(row, column));
        }
        if (mapping.Table == "Friendship")
        {
            if (fromId == toId)
                throw new InvalidOperationException("A friendship cannot connect a user to itself.");
            // Preserve SQL UserA/UserB direction; normalize only the uniqueness key.
            properties["pairKey"] = Neo4jValueMapper.PairKey(Math.Min(fromId, toId), Math.Max(fromId, toId));
        }
        return properties;
    }
}