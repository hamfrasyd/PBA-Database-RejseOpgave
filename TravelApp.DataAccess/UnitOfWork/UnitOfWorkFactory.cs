using Microsoft.Extensions.Logging;
using Neo4j.Driver;
using TravelApp.BusinessLogic.DatabaseSelection;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.DataAccess.MongoRepositories;

namespace TravelApp.DataAccess.UnitOfWork
{

    /// <summary>Creates the selected provider's Unit of Work without exposing SQL types to business logic.</summary>
    public class UnitOfWorkFactory : IUnitOfWorkFactory
    {
        private readonly DatabaseConnectionStrings _connectionStrings;
        private readonly SelectedDatabaseProvider _providerSelection;
        private readonly IDriver _driver;
        private readonly ILoggerFactory _loggerFactory;

        /// <summary>Initializes a new instance of the <see cref="UnitOfWorkFactory"/> class.</summary>
        /// <param name="connectionStrings">The configured database connection strings.</param>
        /// <param name="providerSelection">The selected database provider.</param>
        /// <param name="loggerFactory">The logger factory used by the created unit of work.</param>
        /// <param name="driver">The Neo4j driver instance.</param>
        public UnitOfWorkFactory(DatabaseConnectionStrings connectionStrings, SelectedDatabaseProvider providerSelection, ILoggerFactory loggerFactory, IDriver driver)
        {
            _connectionStrings = connectionStrings;
            _providerSelection = providerSelection;
            _loggerFactory = loggerFactory;
            _driver = driver;
        }

        /// <summary>Creates a unit of work for the selected database provider.</summary>
        /// <returns>A unit of work for the selected database provider.</returns>
        /// <exception cref="NotSupportedException">Thrown when the selected provider is not implemented.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the selected provider is unknown.</exception>
        public IUnitOfWork Create()
        {
            switch (_providerSelection.Provider)
            {
                case DatabaseProviderTypes.Sql:
                    return new SqlUnitOfWork(_connectionStrings.Sql, _loggerFactory.CreateLogger<SqlUnitOfWork>());

                case DatabaseProviderTypes.Mongo:
                    return new MongoUnitOfWork(_connectionStrings.Mongo, _loggerFactory.CreateLogger<MongoUnitOfWork>());

                case DatabaseProviderTypes.Graph:
                    return new GraphUnitOfWork(_driver, _connectionStrings.Neo4jDatabaseName, _loggerFactory.CreateLogger<GraphUnitOfWork>());
                default:
                    throw new InvalidOperationException("Unknown database provider.");
            }
        }
    }
}
