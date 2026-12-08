
using Neo4j.Driver;

namespace TravelDb.Setup.Services;

/// <summary>Checks the Neo4j connection and creates unique id rules.</summary>
public class Neo4jDBService
{
    /// <summary>Checks the Neo4j connection and creates a unique id rule for each node type.</summary>
    /// <param name="uri">The Neo4j address, for example neo4j+s://instance.databases.neo4j.io.</param>
    /// <param name="username">The Aura username, which is the instance id.</param>
    /// <param name="password">The password shown once when the Aura instance was created.</param>
    /// <param name="database">The Aura database name, which is the instance id.</param>
    public async Task InitializeAsync(string uri, string username, string password, string database)
    {
        //Opret forbindelse til Neo4j
        await using var driver = GraphDatabase.Driver(uri, AuthTokens.Basic(username, password));

        //Kontroller forbindelsen
        await driver.VerifyConnectivityAsync();

        //Opret constraints
        string[] queries =
        {
            """
            CREATE CONSTRAINT user_id IF NOT EXISTS
            FOR (u:User)
            REQUIRE u.id IS UNIQUE
            """,

            """
            CREATE CONSTRAINT trip_id IF NOT EXISTS
            FOR (t:Trip)
            REQUIRE t.id IS UNIQUE
            """,

            """
            CREATE CONSTRAINT city_id IF NOT EXISTS
            FOR (c:City)
            REQUIRE c.id IS UNIQUE
            """,

            """
            CREATE CONSTRAINT group_id IF NOT EXISTS
            FOR (g:Group)
            REQUIRE g.id IS UNIQUE
            """,

            """
            CREATE CONSTRAINT achievement_id IF NOT EXISTS
            FOR (a:Achievement)
            REQUIRE a.id IS UNIQUE
            """,

            """
            CREATE CONSTRAINT activity_id IF NOT EXISTS
            FOR (a:Activity)
            REQUIRE a.id IS UNIQUE
            """,

            """
            CREATE CONSTRAINT id_sequence_name IF NOT EXISTS
            FOR (s:IdSequence)
            REQUIRE s.name IS UNIQUE
            """
        };

        await using var session = driver.AsyncSession(config => config.WithDatabase(database));

        foreach (var query in queries)
        {
            var result = await session.RunAsync(query);
            await result.ConsumeAsync();
        }
    }
}
