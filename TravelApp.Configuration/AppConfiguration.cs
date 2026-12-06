using Microsoft.Extensions.Configuration;

namespace TravelApp.Configuration;

/// <summary>Loads database settings from the TravelApp.API appsettings files.</summary>
public static class AppConfiguration
{
    /// <summary>Loads the shared appsettings and the file for the current environment.</summary>
    /// <returns>The connection settings for Development or Production.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a required setting is missing.</exception>
    public static AppDatabaseSettings Load()
    {
        string environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? "Development";

        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        return new AppDatabaseSettings
        {
            EnvironmentName = environmentName,
            IsDevelopment = string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase),
            SqlTravelDb = Require(configuration, "ConnectionStrings:SqlTravelDb"),
            SqlTravelDbSetup = Require(configuration, "ConnectionStrings:SqlTravelDbSetup"),
            SqlTravelDbMaster = Require(configuration, "ConnectionStrings:SqlTravelDbMaster"),
            SqlTravelDbName = Require(configuration, "DatabaseNames:SqlTravelDb"),
            MongoTravelDb = Require(configuration, "ConnectionStrings:MongoTravelDb"),
            MongoTravelDbName = Require(configuration, "DatabaseNames:MongoTravelDb"),
            Neo4jTravelDb = Require(configuration, "ConnectionStrings:Neo4jTravelDb"),
            Neo4jUsername = Require(configuration, "Neo4jLogin:Username"),
            Neo4jPassword = Require(configuration, "Neo4jLogin:Password"),
            Neo4jTravelDbName = Require(configuration, "DatabaseNames:Neo4jTravelDb")
        };
    }

    /// <summary>Reads one required setting.</summary>
    /// <param name="configuration">The loaded appsettings.</param>
    /// <param name="key">The setting name, for example ConnectionStrings:SqlTravelDb.</param>
    /// <returns>The setting value.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the setting is missing or blank.</exception>
    private static string Require(IConfiguration configuration, string key)
    {
        string? value = configuration[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{key} is required.");
        }

        return value;
    }
}
