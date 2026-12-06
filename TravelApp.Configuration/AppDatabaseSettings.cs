namespace TravelApp.Configuration;

/// <summary>Database connection settings for one environment.</summary>
public sealed class AppDatabaseSettings
{
    /// <summary>Gets the environment name, for example Development or Production.</summary>
    public required string EnvironmentName { get; init; }

    /// <summary>Gets a value indicating whether the current environment is Development.</summary>
    public required bool IsDevelopment { get; init; }

    /// <summary>Gets the SQL connection string used by the API.</summary>
    public required string SqlTravelDb { get; init; }

    /// <summary>Gets the SQL connection string used by DbUp and the migrator.</summary>
    public required string SqlTravelDbSetup { get; init; }

    /// <summary>Gets the SQL connection string for the master database.</summary>
    public required string SqlTravelDbMaster { get; init; }

    /// <summary>Gets the SQL database name.</summary>
    public required string SqlTravelDbName { get; init; }

    /// <summary>Gets the MongoDB connection string.</summary>
    public required string MongoTravelDb { get; init; }

    /// <summary>Gets the MongoDB database name.</summary>
    public required string MongoTravelDbName { get; init; }

    /// <summary>Gets the Neo4j address.</summary>
    public required string Neo4jTravelDb { get; init; }

    /// <summary>Gets the Neo4j username.</summary>
    public required string Neo4jUsername { get; init; }

    /// <summary>Gets the Neo4j password.</summary>
    public required string Neo4jPassword { get; init; }

    /// <summary>Gets the Neo4j database name.</summary>
    public required string Neo4jTravelDbName { get; init; }
}
