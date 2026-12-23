using MongoDB.Bson;
using MongoDB.Driver;
using TravelApp.BusinessLogic.Models.Friendships;
using TravelApp.BusinessLogic.Models.Users;
using TravelApp.BusinessLogic.DTOs.Friendships;
using TravelApp.BusinessLogic.Interfaces;
namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Implements database operations for friendships using MongoDB.</summary>
    public class MongoFriendshipRepository : IFriendshipRepository
    {
        private readonly IMongoCollection<BsonDocument> _users;
        private readonly IClientSessionHandle _session;
        private readonly MongoIdGenerator _idGenerator;

        /// <summary>Initializes a new instance of the MongoFriendshipRepository class.</summary>
        public MongoFriendshipRepository(IMongoDatabase database, IClientSessionHandle session, MongoIdGenerator idGenerator)
        {
            _users = database.GetCollection<BsonDocument>("users");
            _session = session;
            _idGenerator = idGenerator;
        }

        /// <summary>Checks whether two users are already friends.</summary>
        public async Task<bool> FriendshipExistsAsync(int firstUserId, int secondUserId)
        {
            var filter = Builders<BsonDocument>.Filter.And(Builders<BsonDocument>.Filter.Eq(
                "_id", firstUserId.ToString()), Builders<BsonDocument>.Filter.Eq(
                "friendships.friend.userId", secondUserId.ToString()));

            bool friendshipExists = await _users.Find(_session, filter).AnyAsync();

            return friendshipExists;
        }

        /// <summary>Retrieves a friendship by its identifier.</summary>
        public async Task<Friendship?> GetByIdAsync(int friendshipId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("friendships._id", friendshipId.ToString());

            BsonDocument? user = await _users.Find(_session, filter).FirstOrDefaultAsync();

            if (user is null)
            {
                return null;
            }

            BsonDocument friendship = user["friendships"].AsBsonArray.Select(value => value.AsBsonDocument)
                .First(item => item["_id"].AsString == friendshipId.ToString());

            BsonDocument friend = friendship["friend"].AsBsonDocument;

            return new Friendship
            {
                Id = int.Parse(friendship["_id"].AsString),
                StartDate = friendship["startDate"].AsBsonDateTime.ToUniversalTime(),

                UserA = new TravelUser
                {
                    Id = int.Parse(user["_id"].AsString),
                    FirstName = user["firstName"].AsString,
                    LastName = user["lastName"].AsString
                },

                UserB = new TravelUser
                {
                    Id = int.Parse(friend["userId"].AsString),
                    FirstName = friend["firstName"].AsString,
                    LastName = friend["lastName"].AsString
                }
            };
        }

        /// <summary>Retrieves the friends of a user.</summary>
        public async Task<List<FriendDTO>> GetFriendsAsync(int userId, int viewerId, bool canSeePrivateFriends)
        {
            BsonDocument? user = await _users.Find(_session, Builders<BsonDocument>.Filter.Eq("_id", userId.ToString())).FirstOrDefaultAsync();

            if (user is null)
            {
                return [];
            }

            List<BsonDocument> friendships = user["friendships"].AsBsonArray.Select(value => value.AsBsonDocument).ToList();

            if (friendships.Count == 0)
            {
                return [];
            }

            List<string> friendIds = friendships.Select(friendship => friendship["friend"]["userId"].AsString).ToList();

            var filter = Builders<BsonDocument>.Filter.In("_id", friendIds);

            if (canSeePrivateFriends is false)
            {
                var visibilityFilter = Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("isPrivate", false),
                    Builders<BsonDocument>.Filter.Eq("_id", viewerId.ToString()));

                filter = Builders<BsonDocument>.Filter.And(filter, visibilityFilter);
            }

            List<BsonDocument> friends = await _users.Find(_session, filter).ToListAsync();

            Dictionary<string, BsonDocument> friendsById = friends.ToDictionary(friend => friend["_id"].AsString);

            List<FriendDTO> result = [];

            foreach (BsonDocument friendship in friendships)
            {
                string friendId = friendship["friend"]["userId"].AsString;

                if (!friendsById.TryGetValue(friendId, out BsonDocument? friend))
                {
                    continue;
                }

                result.Add(new FriendDTO
                {
                    FriendshipId = int.Parse(friendship["_id"].AsString),
                    UserId = int.Parse(friendId),
                    FirstName = friend["firstName"].AsString,
                    LastName = friend["lastName"].AsString,
                    StartDate = friendship["startDate"].AsBsonDateTime.ToUniversalTime()
                });
            }

            return result
                .OrderBy(friend => friend.FirstName)
                .ThenBy(friend => friend.LastName)
                .ThenBy(friend => friend.UserId)
                .ToList();
        }

        /// <summary>Adds a friendship to both users.</summary>
        public async Task AddAsync(Friendship friendship, int firstUserId, int secondUserId)
        {
            var firstUserFilter = Builders<BsonDocument>.Filter.Eq("_id", firstUserId.ToString());

            var secondUserFilter = Builders<BsonDocument>.Filter.Eq("_id", secondUserId.ToString());

            BsonDocument? firstUser = await _users.Find(_session, firstUserFilter).FirstOrDefaultAsync();

            BsonDocument? secondUser = await _users.Find(_session, secondUserFilter).FirstOrDefaultAsync();

            if (firstUser is null || secondUser is null)
            {
                throw new InvalidOperationException("Both users must exist before a friendship can be added.");
            }

            friendship.Id = await _idGenerator.GetNextIdAsync("friendships");

            BsonDocument firstUserFriendship = new()
            {
                { "_id", friendship.Id.ToString()},
                { "startDate", friendship.StartDate},
                { "friend", new BsonDocument{{ "userId", secondUser["_id"]},
                { "firstName", secondUser["firstName"]},
                { "lastName", secondUser["lastName"] }} }
            };

            BsonDocument secondUserFriendship = new()
            {
                { "_id", friendship.Id.ToString() },
                { "startDate", friendship.StartDate },
                {"friend", new BsonDocument{{ "userId", firstUser["_id"] },
                { "firstName", firstUser["firstName"] },
                { "lastName", firstUser["lastName"] }}}
            };

            await _users.UpdateOneAsync(_session, firstUserFilter, Builders<BsonDocument>.Update.Push("friendships", firstUserFriendship));

            await _users.UpdateOneAsync(_session, secondUserFilter, Builders<BsonDocument>.Update.Push( "friendships", secondUserFriendship));
        }

        /// <summary>Removes a friendship from both users.</summary>
        public async Task DeleteAsync(Friendship friendshipFromDb)
        {
            string friendshipId = friendshipFromDb.Id.ToString();

            var filter = Builders<BsonDocument>.Filter.Eq("friendships._id", friendshipId);

            var update = Builders<BsonDocument>.Update.PullFilter<BsonDocument>(
                "friendships", Builders<BsonDocument>.Filter.Eq("_id", friendshipId));

            await _users.UpdateManyAsync(_session, filter, update);
        }
    }
}
