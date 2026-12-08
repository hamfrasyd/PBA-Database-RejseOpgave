using MongoDB.Driver;

namespace TravelApp.DataAccess.UnitOfWork
{
    /// <summary>
    /// Creates and reuses MongoDB clients across Unit of Work instances.
    /// </summary>
    public static class MongoClientProvider
    {
        private static readonly Dictionary<string, IMongoClient> _clients = new();

        // Sikrer, at kun en tråd ad gangen kan hente eller oprette
        // en MongoDB-client, så der ikke oprettes flere clients samtidigt.
        private static readonly object _lock = new();

        /// <summary>
        /// Gets an existing MongoDB client or creates a new one.
        /// </summary>
        public static IMongoClient GetClient(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("MongoDB connection string is required.", nameof(connectionString));
            }

            lock (_lock)
            {
                if (_clients.TryGetValue(connectionString, out var client))
                {
                    return client;
                }

                client = new MongoClient(connectionString);

                _clients.Add(connectionString, client);

                return client;
            }
        }
    }
}