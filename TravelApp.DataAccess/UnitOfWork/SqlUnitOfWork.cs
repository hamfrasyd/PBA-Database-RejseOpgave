using Microsoft.Data.SqlClient;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Interfaces.Repository_Interfaces;
using TravelApp.DataAccess.SQLRepositories;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;

namespace TravelApp.DataAccess.UnitOfWork
{
    /// <summary>Coordinates EF Core repositories over one DbContext and commit boundary.</summary>
    public class SqlUnitOfWork : IUnitOfWork
    {
        private readonly TravelAppContext _context;
        private readonly ILogger<SqlUnitOfWork> _logger;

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
        public ISocialRequestRepository SocialRequests { get; }

        /// <summary>
        /// Initializes a new instance of the SQL unit of work with the specified database connection and logger.
        /// </summary>
        /// <param name="connectionString">The connection string used to configure the SQL Server data context.</param>
        /// <param name="logger">The logger used to record unit-of-work activity and diagnostics.</param>
        public SqlUnitOfWork(IDbContextFactory<TravelAppContext> contextFactory, ILogger<SqlUnitOfWork> logger)
        {
            _logger = logger;

            _context = contextFactory.CreateDbContext();

            Achievements = new SqlAchievementRepository(_context);
            Activities = new SqlActivitiesRepository(_context);
            Locations = new SqlLocationsRepository(_context);
            Trips = new SqlTripRepository(_context);
            Users = new SqlUserRepository(_context);
            Posts = new SqlPostRepository(_context);
            Groups = new SqlGroupRepository(_context);
            Reviews = new SqlReviewRepository(_context);
            Friendships = new SqlFriendshipRepository(_context);
            Invitations = new SqlInvitationRepository(_context);
            SocialRequests = new SqlSocialRequestRepository(_context);
        }

        /// <summary>Persists all pending EF Core changes as one atomic database save.</summary>
        /// <returns>A task that completes when the changes are saved.</returns>
        /// <exception cref="Exception">Rethrown when saving the changes fails.</exception>
        public async Task CommitAsync()
        {
            try
            {
                int changedEntities = await _context.SaveChangesAsync();

                if (_context.Database.CurrentTransaction is not null)
                {
                    await _context.Database.CommitTransactionAsync();
                }

                _logger.LogDebug("Committed {ChangedEntities} TravelDB entities.", changedEntities);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                _logger.LogWarning(exception, "Concurrency conflict while saving TravelDB changes.");
                throw new TravelAppConflictException("The data was changed by another operation.");
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 547 })
            {
                _logger.LogWarning(exception, "Database constraint conflict while saving TravelDB changes.");
                throw new TravelAppConflictException("The operation conflicts with existing data or a database constraint.");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to commit TravelDB changes.");
                throw;
            }
        }

        /// <summary>Releases the database context.</summary>
        /// <returns>A task that completes when the context is disposed.</returns>
        public async ValueTask DisposeAsync()
        {
            await _context.DisposeAsync();
        }
    }
}
