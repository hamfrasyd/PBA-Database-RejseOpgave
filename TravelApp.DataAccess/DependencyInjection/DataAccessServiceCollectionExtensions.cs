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
        public static IServiceCollection AddDataAccess(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            RegisterDatabaseSelection(services, configuration);
            RegisterNeo4jDriver(services, configuration);
            RegisterUnitOfWorkFactory(services);

            return services;
        }

        private static void RegisterDatabaseSelection(
            IServiceCollection services,
            IConfiguration configuration)
        {
            string sqlConnection = Require(
                configuration, "ConnectionStrings:SqlTravelDb");

            services.AddSingleton(new DatabaseConnectionStrings
            {
                Sql = sqlConnection,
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