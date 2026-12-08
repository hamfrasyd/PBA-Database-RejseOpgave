using Neo4j.Driver;

namespace TravelDb.Setup.Services;

/// <summary>Creates the Neo4j uniqueness constraints before importing data.</summary>
public class Neo4jDBService
{
    public async Task InitializeAsync(string uri, string username, string password, string database)
    {
        await using IDriver driver = GraphDatabase.Driver(uri, AuthTokens.Basic(username, password));
        await driver.VerifyConnectivityAsync();
        await using IAsyncSession session = driver.AsyncSession(config => config.WithDatabase(database));

        string[] labels = ["User", "Trip", "City", "Group", "Continent", "Country", "Activity",
            "Achievement", "Review", "Post", "Invite", "ReviewAudit"];
        var queries = labels.Select(label =>
            $"CREATE CONSTRAINT {label.ToLowerInvariant()}_id IF NOT EXISTS FOR (n:`{label}`) REQUIRE n.id IS UNIQUE")
            .ToList();

        queries.AddRange([
            "CREATE CONSTRAINT id_sequence_name IF NOT EXISTS FOR (s:IdSequence) REQUIRE s.name IS UNIQUE",
            "CREATE CONSTRAINT friendship_id IF NOT EXISTS FOR ()-[r:Friend_With]-() REQUIRE r.id IS UNIQUE",
            "CREATE CONSTRAINT friendship_pair IF NOT EXISTS FOR ()-[r:Friend_With]-() REQUIRE r.pairKey IS UNIQUE",
            "CREATE CONSTRAINT achievement_name IF NOT EXISTS FOR (a:Achievement) REQUIRE a.Name IS UNIQUE",
            "CREATE CONSTRAINT invite_pending_key IF NOT EXISTS FOR (i:Invite) REQUIRE i.pendingKey IS UNIQUE"
        ]);

        foreach (string query in queries)
        {
            IResultCursor result = await session.RunAsync(query);
            await result.ConsumeAsync();
        }
    }
}