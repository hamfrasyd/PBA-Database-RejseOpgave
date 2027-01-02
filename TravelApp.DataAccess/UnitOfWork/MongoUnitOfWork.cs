using Microsoft.Extensions.Logging;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Interfaces.Repository_Interfaces;
using TravelApp.BusinessLogic.Models.Achievements;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Serializers;
using TravelApp.DataAccess.MongoRepositories;

namespace TravelApp.DataAccess.UnitOfWork
{
    /// <summary>Coordinates MongoDB repositories and transaction management for a unit of work.</summary>
    public class MongoUnitOfWork : IUnitOfWork
    {
        private readonly IMongoDatabase _database;
        private readonly IClientSessionHandle _session;
        private readonly ILogger<MongoUnitOfWork> _logger;
        private readonly MongoIdGenerator _idGenerator;

        public IAchievementRepository Achievements { get; }
        public IActivitiesRepository Activities { get; }
        public ILocationsRepository Locations { get; }
        public ITripRepository Trips { get; }
        public IUserRepository Users { get; }
        public IPostRepository Posts { get; }
        public IGroupRepository Groups { get; }
        public IReviewRepository Reviews { get; }
        public IFriendshipRepository Friendships { get; }
        public IInvitationRepository Invitations { get; }
        /// <inheritdoc/>
        public IActivityRecommendationRepository ActivityRecommendations => throw new NotSupportedException("Activity recommendations are currently supported only for SQL."); 
        
        static MongoUnitOfWork()
        {
            RegisterMongoConventions();
        }

        public MongoUnitOfWork(string connectionString, ILogger<MongoUnitOfWork> logger)
        {
            _logger = logger;

            IMongoClient client = MongoClientProvider.GetClient(connectionString);

            _database = client.GetDatabase("TravelDb");

            _session = client.StartSession();
            _session.StartTransaction();

             _idGenerator = new MongoIdGenerator(_database, _session);

            Achievements = new MongoAchievementRepository(_database, _session);
            Activities = new MongoActivitiesRepository(_database, _session, _idGenerator);
            //Locations = new MongoLocationsRepository(_database, _session, _idGenerator);
            //Trips = new MongoTripRepository(_database, _session);
            Users = new MongoUserRepository(_database, _session, _idGenerator);
            Posts = new MongoPostRepository(_database, _session, _idGenerator);
            //Groups = new MongoGroupRepository(_database, _session);
            //Reviews = new MongoReviewRepository(_database, _session);
            Friendships = new MongoFriendshipRepository(_database, _session, _idGenerator);
            //Invitations = new MongoInvitationRepository(_database, _session);
        }

        private static void RegisterMongoConventions()
        {
            var conventionPack = new ConventionPack
            {
                new CamelCaseElementNameConvention()
            };

            ConventionRegistry.Register(
                "TravelAppCamelCase",
                conventionPack,
                type => true);

            BsonClassMap.RegisterClassMap<Achievement>(classMap =>
            {
                classMap.AutoMap();

                classMap.MapIdMember(a => a.Id)
                    .SetSerializer(new Int32Serializer(BsonType.String));
            });
        }

        public async Task CommitAsync()
        {
            await _session.CommitTransactionAsync();
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (_session.IsInTransaction)
                {
                    await _session.AbortTransactionAsync();
                }
            }
            finally
            {
                _session.Dispose();
            }
        }
    }
}