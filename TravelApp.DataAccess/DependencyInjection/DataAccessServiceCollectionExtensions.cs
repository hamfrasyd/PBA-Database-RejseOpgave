using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Neo4j.Driver;
using TravelApp.BusinessLogic.DatabaseSelection;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.DataAccess.UnitOfWork;

namespace TravelApp.DataAccess.DependencyInjection
{
    /// <summary>
    /// Registers database configuration and the
    /// provider-neutral Unit of Work factory.
    /// </summary>
    public static class DataAccessServiceCollectionExtensions
    {
        /// <summary>Holds the connection string for the SQL database.</summary>
        public static string sqlConnection { get; set; } = string.Empty;
        /// </summary>Holds the connection string for the MongoDB database.</summary>
        public static string mongoConnection { get; set; } = string.Empty;
        /// <summary>Holds the connection string for the Neo4j database</summary>
        public static string neo4jConnection { get; set; } = string.Empty;

        /// <summary>Registers data access services.</summary>
        /// <param name="services">The service collection to register data access in.</param>
        /// <param name="configuration">The application configuration that contains the connection strings.</param>
        /// <returns>The same service collection, so registration can be chained.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the SQL connection string is missing or empty.</exception>
        public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
        {
            RegisterDatabaseSelection(services, configuration);
            RegisterNeo4jDriver(services, configuration);
            RegisterUnitOfWorkFactory(services);

            return services;
        }
        private static void RegisterDatabaseSelection(IServiceCollection services, IConfiguration configuration)
        {
            sqlConnection = GetSqlConnectionString(configuration);
            mongoConnection = GetMongoConnectionString(configuration);

        private static void RegisterDatabaseSelection(
            IServiceCollection services,
            IConfiguration configuration)
        {
            string sqlConnection = Require(
                configuration, "ConnectionStrings:SqlTravelDb");

            services.AddSingleton(new DatabaseConnectionStrings
            {
                Sql = sqlConnection,
                Mongo = mongoConnection,
                Neo4j = configuration["ConnectionStrings:Neo4jTravelDb"]
                Mongo = configuration["ConnectionStrings:MongoTravelDb"],
                Neo4j = Require(configuration, "ConnectionStrings:Neo4jTravelDb"),
                Neo4jDatabaseName = Require(configuration, "DatabaseNames:Neo4jTravelDb")
            });
        }

        private static void RegisterNeo4jDriver(
            IServiceCollection services,
            IConfiguration configuration)
        {
            string uri = Require(
                configuration, "ConnectionStrings:Neo4jTravelDb");

            string username = Require(
                configuration, "Neo4jLogin:Username");

            string password = Require(
                configuration, "Neo4jLogin:Password");

            services.AddSingleton<IDriver>(_ =>
                GraphDatabase.Driver(
                    uri,
                    AuthTokens.Basic(username, password)));
        }

        private static void RegisterUnitOfWorkFactory(
            IServiceCollection services)
        {
            services.AddScoped<IUnitOfWorkFactory, UnitOfWorkFactory>();
        }

        private static string GetSqlConnectionString(IConfiguration configuration)
        {
            string connection = configuration["ConnectionStrings:SqlTravelDb"] ?? throw new InvalidOperationException("ConnectionStrings:SqlTravelDb is required.");

            if (string.IsNullOrWhiteSpace(connection))
            {
                throw new InvalidOperationException("ConnectionStrings:SqlTravelDb cannot be empty.");
            }
            return connection;
        }

        private static string GetMongoConnectionString(IConfiguration configuration)
        {
            string connection = configuration["ConnectionStrings:MongoTravelDb"] ?? throw new InvalidOperationException("ConnectionStrings:MongoTravelDb is required.");
            
            if (string.IsNullOrWhiteSpace(connection))
            {
                throw new InvalidOperationException("ConnectionStrings:MongoTravelDb cannot be empty.");
            }
            return connection;
        }

        private static string Require(
            IConfiguration configuration,
            string key)
        {
            string? value = configuration[key];

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(
                    $"{key} is required.");
            }

            return value;
        }
    }
}