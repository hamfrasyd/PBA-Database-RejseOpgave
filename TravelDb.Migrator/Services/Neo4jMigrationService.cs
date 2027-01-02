
using Neo4j.Driver;
using TravelDb.Migrator.Models;

namespace TravelDb.Migrator.Services;

/// <summary>Copies the SQL data into Neo4j.</summary>
public class Neo4jMigrationService
{
    private readonly string _uri;
    private readonly string _username;
    private readonly string _password;
    private readonly string _database;

    /// <summary>Stores the Neo4j address, user, and database.</summary>
    /// <param name="uri">The Neo4j address, for example neo4j+s://instance.databases.neo4j.io.</param>
    /// <param name="username">The Aura username, which is the instance id.</param>
    /// <param name="password">The password shown once when the Aura instance was created.</param>
    /// <param name="database">The Aura database name, which is the instance id.</param>
    public Neo4jMigrationService(string uri, string username, string password, string database)
    {
        _uri = uri;
        _username = username;
        _password = password;
        _database = database;
    }

    /// <summary>Creates Neo4j nodes and the links between them.</summary>
    /// <param name="snapshot">The copied SQL data.</param>
    /// <returns>A task that finishes when the graph has been written.</returns>
    // Migrerer SQL-data til Neo4j.
    public async Task MigrateAsync(SqlSnapshot snapshot)
    {
        // Opretter forbindelse til Neo4j.
        await using var driver = GraphDatabase.Driver(_uri, AuthTokens.Basic(_username, _password));

        // Kontrollerer at Neo4j er tilgængelig.
        await driver.VerifyConnectivityAsync();

        // Opretter en session til databasen.
        await using var session = driver.AsyncSession(config => config.WithDatabase(_database));

        // Opretter først nodes fra SQL-tabellerne.
        await Neo4jNodeMapper.MigrateAsync(session, snapshot);

        // Opretter derefter relationships mellem nodes.
        await Neo4jRelationshipMapper.MigrateAsync(session, snapshot);

        await InitializeActivitySequenceAsync(session);
        await InitializeFriendshipSequenceAsync(session);
        await InitializeUserSequenceAsync(session);
        await InitializePostSequenceAsync(session);
        await InitializeCitySequenceAsync(session);
        await InitializeTripSequenceAsync(session);
    }

    /// <summary>
    /// Initializes the activity ID sequence from migrated data.
    /// </summary>
    private static async Task InitializeActivitySequenceAsync(IAsyncSession session)
    {
        const string query = """
        MATCH (activity:Activity)
        WITH coalesce(max(activity.id), 0) AS maxId
        MERGE (sequence:IdSequence {name: 'Activity'})
        ON CREATE SET sequence.value = maxId
        ON MATCH SET sequence.value =
            CASE
                WHEN sequence.value < maxId THEN maxId
                ELSE sequence.value
            END
        """;

        IResultCursor result = await session.RunAsync(query);

        await result.ConsumeAsync(); 
    }

    /// <summary>Initializes the friendship ID sequence from migrated data.</summary>
    private static async Task InitializeFriendshipSequenceAsync(IAsyncSession session)
    {
        const string query = """
        MATCH ()-[friendship:Friend_With]->()
        WITH coalesce(max(friendship.Id), 0) AS maxId
        MERGE (sequence:IdSequence {name: 'Friendship'})
        ON CREATE SET sequence.value = maxId
        ON MATCH SET sequence.value =
            CASE
                WHEN sequence.value < maxId THEN maxId
                ELSE sequence.value
            END
        """;

        IResultCursor result = await session.RunAsync(query);

        await result.ConsumeAsync();
    }
    
    /// <summary>Initializes the user ID sequence from migrated data.</summary>
    private static async Task InitializeUserSequenceAsync(IAsyncSession session)
    {
        const string query = """
            MATCH (user:User)

            WITH coalesce(max(user.id), 0) AS maxId

            MERGE (sequence:IdSequence {name: 'User'})

            ON CREATE SET sequence.value = maxId

            ON MATCH SET sequence.value =
                CASE
                    WHEN sequence.value < maxId THEN maxId
                    ELSE sequence.value
                END
            """;

        IResultCursor result = await session.RunAsync(query);

        await result.ConsumeAsync();
    }

    /// <summary>Initializes the post ID sequence from migrated data.</summary>
    private static async Task InitializePostSequenceAsync(IAsyncSession session)
    {
        const string query = """
            MATCH (post:Post)

            WITH coalesce(max(post.id), 0) AS maxId

            MERGE (sequence:IdSequence {name: 'Post'})
            
            ON CREATE SET sequence.value = maxId
            
            ON MATCH SET sequence.value =
                CASE
                    WHEN sequence.value < maxId THEN maxId
                    ELSE sequence.value
                END
            """;

        IResultCursor result = await session.RunAsync(query);

        await result.ConsumeAsync();
    }

    /// <summary>Initializes the city ID sequence from migrated data.</summary>
    private static async Task InitializeCitySequenceAsync(IAsyncSession session)
    {
        const string query = """
            MATCH (city:City)

            WITH coalesce(max(city.id), 0) AS maxId

            MERGE (sequence:IdSequence {name: 'City'})
            
            ON CREATE SET sequence.value = maxId
            
            ON MATCH SET sequence.value =
                CASE
                    WHEN sequence.value < maxId THEN maxId
                    ELSE sequence.value
                END
            """;

        IResultCursor result = await session.RunAsync(query);

        await result.ConsumeAsync();
    }

    /// <summary>Initializes the trip ID sequence from migrated data.</summary>
    private static async Task InitializeTripSequenceAsync(IAsyncSession session)
    {
        const string query = """
            MATCH (trip:Trip)

            WITH coalesce(max(trip.id), 0) AS maxId

            MERGE (sequence:IdSequence {name: 'Trip'})
            
            ON CREATE SET sequence.value = maxId
            
            ON MATCH SET sequence.value =
                CASE
                    WHEN sequence.value < maxId THEN maxId
                    ELSE sequence.value
                END
            """;

        IResultCursor result = await session.RunAsync(query);

        await result.ConsumeAsync();
    }
}
