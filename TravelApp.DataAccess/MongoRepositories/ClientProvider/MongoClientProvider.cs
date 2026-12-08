using System.Collections.Concurrent;
using MongoDB.Driver;

namespace TravelApp.DataAccess.UnitOfWork
{
    public static class MongoClientProvider
    {
        private static readonly
            ConcurrentDictionary<string, Lazy<MongoClient>>
            _clients = new();

        public static IMongoClient GetClient(string connectionString)
        {
            return _clients.GetOrAdd(
                connectionString,
                connection => new Lazy<MongoClient>(
                    () => new MongoClient(connection))
            ).Value;
        }
    }
}