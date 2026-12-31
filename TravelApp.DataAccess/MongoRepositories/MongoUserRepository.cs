using MongoDB.Bson;
using MongoDB.Driver;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.DTOs.Users;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.DataAccess.MongoRepositories
{
    public class MongoUserRepository : IUserRepository
    {
        private readonly IMongoCollection<BsonDocument> _users;
        private readonly IClientSessionHandle _session;

        public MongoUserRepository(
            IMongoDatabase database,
            IClientSessionHandle session)
        {
            _users = database.GetCollection<BsonDocument>("users");
            _session = session;
        }

        /// <inheritdoc />
        public async Task<TravelUser?> GetByIdAsync(int userId)
        {
            FilterDefinition<BsonDocument> filter =
                Builders<BsonDocument>.Filter.Eq("_id", userId.ToString());

            BsonDocument? user = await _users
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            return user is null ? null : MapUser(user);
        }

        private static TravelUser MapUser(BsonDocument user)
        {
            return new TravelUser
            {
                Id = int.Parse(user["_id"].AsString),
                FirstName = user["firstName"].AsString,
                LastName = user["lastName"].AsString,
                Birthday = DateOnly.FromDateTime(
                    user["birthday"].AsBsonDateTime.ToUniversalTime()),
                IsPrivate = user["isPrivate"].AsBoolean,
                CreatedAt = user["createdAt"].AsBsonDateTime.ToUniversalTime()
            };
        }

        public Task AddAsync(TravelUser user)
        {
            throw new NotImplementedException();
        }

        public Task<List<UserProfileView>> GetProfilesAsync(UserProfileSearchDTO profileSearch)
        {
            throw new NotImplementedException();
        }

        public Task<List<VisitedCountryDTO>> GetVisitedCountriesAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public Task<bool> UserExistsAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public Task<UserProfileView?> GetProfileAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public Task<bool> UpdateUserAsync(UserBasicInfoDto userToUpdate)
        {
            throw new NotImplementedException();
        }

        public Task DeleteAsync(int userId)
        {
            throw new NotImplementedException();
        }
    }
}
