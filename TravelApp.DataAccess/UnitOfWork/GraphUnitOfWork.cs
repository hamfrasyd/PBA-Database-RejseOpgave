using Microsoft.Extensions.Logging;
using Neo4j.Driver;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Interfaces.Repository_Interfaces;
using TravelApp.DataAccess.GraphRepositories;
using TravelApp.DataAccess.GraphRepositories.Transaction;
namespace TravelApp.DataAccess.UnitOfWork
{
    /// <summary>
    /// Coordinates Graph repositories over one Neo4j transaction.
    /// </summary>
    public class GraphUnitOfWork : IUnitOfWork
    {
        private readonly GraphTransaction _transaction;
        private readonly ILogger<GraphUnitOfWork> _logger;

        /// <inheritdoc/>
        public IAchievementRepository Achievements { get; }
        /// <inheritdoc/>
        public IActivitiesRepository Activities { get; }
        /// <inheritdoc/>
        public ILocationsRepository Locations { get; }
        /// <inheritdoc/>
        public ITripRepository Trips { get; }
        /// <inheritdoc/>
        public IUserRepository Users { get; }
        /// <inheritdoc/>
        public IPostRepository Posts { get; }
        /// <inheritdoc/>
        public IGroupRepository Groups { get; }
        /// <inheritdoc/>
        public IReviewRepository Reviews { get; }
        /// <inheritdoc/>
        public IFriendshipRepository Friendships { get; }
        /// <inheritdoc/>
        public IInvitationRepository Invitations { get; }

        /// <summary>
        /// Initializes a new instance of the SQL unit of work with the specified database connection and logger.
        /// </summary>
        /// <param name="connectionString">The connection string used to configure the SQL Server data context.</param>
        /// <param name="logger">The logger used to record unit-of-work activity and diagnostics.</param>
        public GraphUnitOfWork(IDriver driver, string database, ILogger<GraphUnitOfWork> logger)
        {
            _logger = logger;
            _transaction = new GraphTransaction(driver, database);

            Achievements = new GraphAchievementRepository(_transaction);
            //Activities = new GraphActivitiesRepository(_transaction);
            //Locations = new GraphLocationsRepository(_transaction);
            //Trips = new GraphTripRepository(_transaction);
            //Users = new GraphUserRepository(_transaction);
            //Posts = new GraphPostRepository(_transaction);
            //Groups = new GraphGroupRepository(_transaction);
            //Reviews = new GraphReviewRepository(_transaction);
            //Friendships = new GraphFriendshipRepository(_transaction);
            //Invitations = new GraphInvitationRepository(_transaction);
        }

        /// <summary>
        /// Commits all changes in the Neo4j transaction.
        /// </summary>
        public async Task CommitAsync()
        {
            try
            {
                await _transaction.CommitAsync();

                _logger.LogDebug("Committed TravelDB graph transaction.");
            }
            catch (Exception exception)
            {
                _logger.LogError( exception, "Failed to commit TravelDB graph changes.");
                throw;
            }
        }

        /// <summary>
        /// Releases the Neo4j transaction and session.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            await _transaction.DisposeAsync();
        }
    }
}
