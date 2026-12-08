using MongoDB.Bson;
using MongoDB.Driver;

namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Generates sequential IDs for MongoDB documents.</summary>
    public class MongoIdGenerator
    {
        private readonly IMongoCollection<BsonDocument> _counters;
        private readonly IClientSessionHandle _session;

        public MongoIdGenerator(
            IMongoDatabase database,
            IClientSessionHandle session)
        {
            _counters = database.GetCollection<BsonDocument>("counters");
            _session = session;
        }

        public async Task<int> GetNextIdAsync(string collectionName)
        {
            var counter = await _counters.FindOneAndUpdateAsync(
                _session,
                Builders<BsonDocument>.Filter.Eq("_id", collectionName),
                Builders<BsonDocument>.Update.Inc("value", 1),
                new FindOneAndUpdateOptions<BsonDocument>
                {
                    ReturnDocument = ReturnDocument.After
                });

            if (counter is null)
            {
                throw new InvalidOperationException(
                    $"ID counter for {collectionName} is not initialized.");
            }

            return counter["value"].ToInt32();
        }
    }
}