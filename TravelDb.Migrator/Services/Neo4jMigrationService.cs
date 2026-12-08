using Neo4j.Driver;
using TravelDb.Migrator.Models;

namespace TravelDb.Migrator.Services;

/// <summary>Imports a SQL snapshot into a fresh Neo4j graph.</summary>
public class Neo4jMigrationService(string uri, string username, string password, string database)
{
    private static readonly string[] SequenceNames =
    [
        "Continent", "Country", "City", "Activity", "Trip", "User", "Review", "Post",
        "Achievement", "Invite", "Group", "ReviewAudit", "Friendship"
    ];

    /// <summary>Creates and validates the graph in one transaction (for the demo dataset).</summary>
    public async Task MigrateAsync(SqlSnapshot snapshot)
    {
        await using IDriver driver = GraphDatabase.Driver(uri, AuthTokens.Basic(username, password));
        await driver.VerifyConnectivityAsync();
        await using IAsyncSession session = driver.AsyncSession(config => config.WithDatabase(database));
        await using IAsyncTransaction transaction = await session.BeginTransactionAsync();

        // Never silently overwrite or delete graph data. This version is a fresh import, not a sync.
        await Neo4jNodeMapper.CheckCountAsync(transaction,
            "MATCH (n) RETURN count(n) AS total", new { }, 0,
            "Target graph must be empty before a fresh import");

        long nodeCount = await Neo4jNodeMapper.MigrateAsync(transaction, snapshot);
        long relationshipCount = await Neo4jRelationshipMapper.MigrateAsync(transaction, snapshot);
        await InitializeSequencesAsync(transaction, snapshot);

        await Neo4jNodeMapper.CheckCountAsync(transaction,
            "MATCH (n) RETURN count(n) AS total", new { }, nodeCount + SequenceNames.Length, "Graph node total");
        await Neo4jNodeMapper.CheckCountAsync(transaction,
            "MATCH ()-[r]->() RETURN count(r) AS total", new { }, relationshipCount, "Graph relationship total");

        await transaction.CommitAsync();
        Console.WriteLine($"Neo4j validated: {nodeCount} data nodes, {relationshipCount} relationships, {SequenceNames.Length} sequences.");
    }

    private static async Task InitializeSequencesAsync(IAsyncTransaction transaction, SqlSnapshot snapshot)
    {
        const string query = """
            MERGE (s:IdSequence {name: $name})
            ON CREATE SET s.value = $maxId
            ON MATCH SET s.value = CASE WHEN s.value < $maxId THEN $maxId ELSE s.value END
            RETURN count(s) AS total
            """;

        foreach (string name in SequenceNames)
        {
            long maxId = snapshot.GetRows("dbo." + name)
                .Select(row => Neo4jValueMapper.ReadId(row, "Id"))
                .DefaultIfEmpty(0L).Max();
            await Neo4jNodeMapper.CheckCountAsync(transaction, query, new { name, maxId }, 1, $"Sequence {name}");
        }
    }
}