using MongoDB.Bson;
using MongoDB.Driver;
using TravelApp.BusinessLogic.Models.Users;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.DTOs.Users;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using System.Text.RegularExpressions;
using TravelApp.BusinessLogic.Interfaces;


namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Implements database operations for users using MongoDB.</summary>
    public class MongoUserRepository : IUserRepository
    {
        private readonly IMongoCollection<BsonDocument> _users;
        private readonly IMongoCollection<BsonDocument> _trips;
        private readonly IMongoCollection<BsonDocument> _cities;
        private readonly IMongoCollection<BsonDocument> _groups;
        private readonly IClientSessionHandle _session;
        private readonly MongoIdGenerator _idGenerator;

        /// <summary>Initializes a new instance of the MongoUserRepository class.</summary>
        public MongoUserRepository(IMongoDatabase database, IClientSessionHandle session, MongoIdGenerator idGenerator)
        {
            _users = database.GetCollection<BsonDocument>("users");
            _trips = database.GetCollection<BsonDocument>("trips");
            _cities = database.GetCollection<BsonDocument>("cities");
            _groups = database.GetCollection<BsonDocument>("groups");
            _session = session;
            _idGenerator = idGenerator;
        }

        /// <summary>Checks whether a user exists.</summary>
        public async Task<bool> UserExistsAsync(int userId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", userId.ToString());

            bool userExists = await _users.Find(_session, filter).AnyAsync();

            return userExists;
        }

        /// <summary>Retrieves a user by their identifier.</summary>
        public async Task<TravelUser?> GetByIdAsync(int userId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", userId.ToString());

            BsonDocument? user = await _users.Find(_session, filter).FirstOrDefaultAsync();

            if (user is null)
            {
                return null;
            }

            return new TravelUser
            {
                Id = int.Parse(user["_id"].AsString),
                FirstName = user["firstName"].AsString,
                LastName = user["lastName"].AsString,
                Birthday = DateOnly.FromDateTime(user["birthday"].AsBsonDateTime.ToUniversalTime()),
                IsPrivate = user["isPrivate"].AsBoolean,
                CreatedAt = user["createdAt"].AsBsonDateTime.ToUniversalTime()
            };
        }
        /// <summary>Retrieves countries visited by a user on completed trips.</summary>
        public async Task<List<VisitedCountryDTO>> GetVisitedCountriesAsync(int userId)
        {
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("participants.userId", userId.ToString()),
                Builders<BsonDocument>.Filter.Eq("isCompleted", true));

            var projection = Builders<BsonDocument>.Projection.Include("destinations.city.country").Exclude("_id");

            List<BsonDocument> trips = await _trips.Find(_session, filter).Project(projection).ToListAsync();

            List<VisitedCountryDTO> result = trips.SelectMany(trip => trip["destinations"].AsBsonArray).Select(destination =>
                {
                    BsonDocument country = destination["city"]["country"].AsBsonDocument;

                    return new VisitedCountryDTO
                    {
                        Id = int.Parse(country["countryId"].AsString),
                        ContinentId = int.Parse(country["continent"]["continentId"].AsString),
                        Name = country["name"].AsString
                    };
                }).DistinctBy(country => country.Id).OrderBy(country => country.Name).ToList();

            return result;
        }

        /// <summary>Retrieves a detailed user profile by its identifier.</summary>
        public async Task<UserProfileView?> GetProfileAsync(int userId)
        {
            string id = userId.ToString();

            BsonDocument? user = await _users.Find(_session, Builders<BsonDocument>.Filter.Eq("_id", id)).FirstOrDefaultAsync();

            if (user is null || user["city"].IsBsonNull)
            {
                return null;
            }

            var participantFilter = Builders<BsonDocument>.Filter.Eq("participants.userId", id);

            long completedTrips = await _trips.CountDocumentsAsync(_session,
                Builders<BsonDocument>.Filter.And(participantFilter,
                    Builders<BsonDocument>.Filter.Eq("isCompleted", true)));

            long plannedTrips = await _trips.CountDocumentsAsync(_session,
                Builders<BsonDocument>.Filter.And(participantFilter,
                    Builders<BsonDocument>.Filter.Eq("isCompleted", false)));

            BsonDocument[] reviewPipeline =
            [
                new BsonDocument("$match",
                new BsonDocument("reviews.user.userId", id)),
                new BsonDocument("$unwind", "$reviews"),
                new BsonDocument("$match",
                new BsonDocument("reviews.user.userId", id)),
                new BsonDocument("$count", "count")
            ];

            BsonDocument? reviewResult = await _trips.Aggregate<BsonDocument>(_session, reviewPipeline).FirstOrDefaultAsync();

            int reviewCount = reviewResult is null ? 0 : reviewResult["count"].ToInt32();

            return MapProfile(user, checked((int)completedTrips), checked((int)plannedTrips), reviewCount);
        }

        /// <summary>Retrieves user profiles matching the search options.</summary>
        public async Task<List<UserProfileView>> GetProfilesAsync(UserProfileSearchDTO profileSearch)
        {
            var filter = Builders<BsonDocument>.Filter.Ne("city", BsonNull.Value);

            if (profileSearch.IncludePrivateProfiles is false)
            {
                filter &= Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("isPrivate", false),
                    Builders<BsonDocument>.Filter.Eq("_id", profileSearch.CurrentUserId.ToString()));
            }

            if (!string.IsNullOrWhiteSpace(profileSearch.Search))
            {
                filter &= new BsonDocument("$expr", new BsonDocument("$regexMatch", new BsonDocument{
                {
                    "input", new BsonDocument("$concat", new BsonArray
                        {
                            "$firstName", " ", "$lastName"
                        })
                },
                { "regex", Regex.Escape(profileSearch.Search) },
                { "options", "i" }}));
            }

            var sort = profileSearch.Descending ? Builders<BsonDocument>.Sort.Descending("_id") : Builders<BsonDocument>.Sort.Ascending("_id");

            List<BsonDocument> users = await _users.Find(_session, filter, new FindOptions
            {
                Collation = new Collation("en", numericOrdering: true)
            }).Sort(sort).ToListAsync();

            if (users.Count == 0)
            {
                return [];
            }

            BsonArray userIds = new(users.Select(user => user["_id"]));

            BsonDocument[] tripPipeline =
            [
                new BsonDocument("$match",
                new BsonDocument("participants.userId",
                new BsonDocument("$in", userIds))),
                new BsonDocument("$unwind", "$participants"),
                new BsonDocument("$match",
                new BsonDocument("participants.userId",
                new BsonDocument("$in", userIds))),
                new BsonDocument("$group", new BsonDocument
                {
                    { "_id", "$participants.userId" },
                    {"completedTrips", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                    {
                        new BsonDocument("$eq", new BsonArray { "$isCompleted", true }), 1, 0
                    }))
                },
                {
                "plannedTrips", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                    {
                        new BsonDocument("$eq", new BsonArray { "$isCompleted", false }), 1, 0
                    }))
                }})
            ];

            List<BsonDocument> tripStatistics = await _trips.Aggregate<BsonDocument>(_session, tripPipeline).ToListAsync();

            BsonDocument[] reviewPipeline =
            [
                new BsonDocument("$match",
                new BsonDocument("reviews.user.userId",
                new BsonDocument("$in", userIds))),
                new BsonDocument("$unwind", "$reviews"),
                new BsonDocument("$match",
                new BsonDocument("reviews.user.userId",
                new BsonDocument("$in", userIds))),
                new BsonDocument("$group", new BsonDocument
                {
                    { "_id", "$reviews.user.userId" },
                    { "count", new BsonDocument("$sum", 1)
                }})
            ];

            List<BsonDocument> reviewStatistics = await _trips.Aggregate<BsonDocument>(_session, reviewPipeline).ToListAsync();

            Dictionary<string, BsonDocument> tripsByUser = tripStatistics.ToDictionary(statistic => statistic["_id"].AsString);

            Dictionary<string, int> reviewsByUser = reviewStatistics.ToDictionary(
                statistic => statistic["_id"].AsString,
                statistic => statistic["count"].ToInt32());

            return users.Select(user =>
            {
                string id = user["_id"].AsString;

                tripsByUser.TryGetValue(id, out BsonDocument? tripStats);

                int completedTrips = tripStats is null ? 0 : tripStats["completedTrips"].ToInt32();

                int plannedTrips = tripStats is null ? 0 : tripStats["plannedTrips"].ToInt32();

                int reviewCount = reviewsByUser.GetValueOrDefault(id);

                return MapProfile(user, completedTrips, plannedTrips, reviewCount);
            }).ToList();
        }

        /// <summary>Updates a user's basic information and embedded name copies.</summary>
        public async Task<bool> UpdateUserAsync(UserBasicInfoDto userToUpdate)
        {
            string id = userToUpdate.Id.ToString();

            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);

            BsonDocument? user = await _users.Find(_session, filter).FirstOrDefaultAsync();

            if (user is null)
            {
                return false;
            }

            BsonDocument city = await GetEmbeddedCityAsync(userToUpdate.CityId);

            string firstName = string.IsNullOrEmpty(userToUpdate.FirstName) ? user["firstName"].AsString : userToUpdate.FirstName;

            string lastName = string.IsNullOrEmpty(userToUpdate.LastName) ? user["lastName"].AsString : userToUpdate.LastName;

            bool isPrivate = userToUpdate.IsPrivate ?? user["isPrivate"].AsBoolean;

            var update = Builders<BsonDocument>.Update.Set("firstName", firstName).Set("lastName", lastName).Set("isPrivate", isPrivate).Set("city", city);

            UpdateResult result = await _users.UpdateOneAsync(_session, filter, update);

            if (result.MatchedCount == 0)
            {
                return false;
            }

            bool nameChanged = firstName != user["firstName"].AsString || lastName != user["lastName"].AsString;

            if (nameChanged)
            {
                await UpdateEmbeddedUserNamesAsync(_users, "friendships", "friend", id, firstName, lastName);
                await UpdateEmbeddedUserNamesAsync(_users, "invitesSent", "recipient", id, firstName, lastName);
                await UpdateEmbeddedUserNamesAsync(_users, "invitesReceived", "sender", id, firstName, lastName);
                await UpdateEmbeddedUserNamesAsync(_trips, "reviews", "user", id, firstName, lastName);
                await UpdateEmbeddedUserNamesAsync(_groups, "users", "", id, firstName, lastName);
            }

            return true;
        }

        /// <summary>Creates a user document with an embedded home city.</summary>
        public async Task AddAsync(TravelUser user)
        {
            if (user.City is null)
            {
                throw new InvalidOperationException("A home city is required when creating a user.");
            }

            BsonDocument city = await GetEmbeddedCityAsync(user.City.Id);

            user.Id = await _idGenerator.GetNextIdAsync("users");

            BsonDocument document = new()
            {
                { "_id", user.Id.ToString() },
                { "firstName", user.FirstName },
                { "lastName", user.LastName },
                { "birthday", new BsonDateTime(user.Birthday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))},
                { "isPrivate", user.IsPrivate },
                { "createdAt", new BsonDateTime(DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc))},
                { "city", city },
                { "friendships", new BsonArray() },
                { "posts", new BsonArray() },
                { "achievements", new BsonArray() },
                { "earnedAchievements", new BsonArray() },
                { "invitesSent", new BsonArray() },
                { "invitesReceived", new BsonArray() }
            };

            await _users.InsertOneAsync(_session, document);
        }

        /// <summary>Deletes a user when no blocking domain references exist.</summary>
        public async Task DeleteAsync(int userId)
        {
            string id = userId.ToString();

            var userFilter = Builders<BsonDocument>.Filter.Eq("_id", id);

            BsonDocument? user = await _users .Find(_session, userFilter) .FirstOrDefaultAsync();

            if (user is null)
            {
                throw new TravelAppNotFoundException($"User with ID {userId} was not found.");
            }

            bool hasBlockingData =
                user["friendships"].AsBsonArray.Count > 0 ||
                user["posts"].AsBsonArray.Count > 0 ||
                user["invitesSent"].AsBsonArray.Count > 0 ||
                user["invitesReceived"].AsBsonArray.Count > 0;

            if (hasBlockingData)
            {
                throw new TravelAppConflictException("The user still has friendships, posts, or invitations.");
            }

            var referenceFilter = Builders<BsonDocument>.Filter.Or(
                Builders<BsonDocument>.Filter.Eq("friendships.friend.userId", id),
                Builders<BsonDocument>.Filter.Eq("invitesSent.recipient.userId", id),
                Builders<BsonDocument>.Filter.Eq("invitesReceived.sender.userId", id));

            bool hasUserReferences = await _users.Find(_session, referenceFilter).AnyAsync();

            bool hasReviews = await _trips.Find(_session, Builders<BsonDocument>.Filter.Eq("reviews.user.userId", id)).AnyAsync();

            if (hasUserReferences || hasReviews)
            {
                throw new TravelAppConflictException("The user is still referenced by friendships, invitations, or reviews.");
            }

            await _trips.UpdateManyAsync(_session,
                Builders<BsonDocument>.Filter.Eq("participants.userId", id),
                Builders<BsonDocument>.Update.PullFilter<BsonDocument>("participants",
                    new BsonDocument("userId", id)));

            await _groups.UpdateManyAsync(_session,
                Builders<BsonDocument>.Filter.Eq("users.userId", id),
                Builders<BsonDocument>.Update.PullFilter<BsonDocument>("users",
                    new BsonDocument("userId", id)));

            await _users.DeleteOneAsync(_session, userFilter);
        }

        /// <summary>Maps a user document and statistics to a profile.</summary>
        private static UserProfileView MapProfile(BsonDocument user, int completedTrips, int plannedTrips, int reviewCount)
        {
            BsonDocument city = user["city"].AsBsonDocument;

            DateOnly birthday = DateOnly.FromDateTime(user["birthday"].AsBsonDateTime.ToUniversalTime());

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            int age = today.Year - birthday.Year;

            if (birthday.AddYears(age) > today)
            {
                age--;
            }

            return new UserProfileView
            {
                UserId = int.Parse(user["_id"].AsString),
                FullName = user["firstName"].AsString + " " + user["lastName"].AsString,
                Age = age,
                HomeCity = city["name"].AsString,
                HomeCountry = city["country"]["name"].AsString,
                IsPrivate = user["isPrivate"].AsBoolean,
                MemberSince = user["createdAt"].AsBsonDateTime.ToUniversalTime(),
                FriendCount = user["friendships"].AsBsonArray.Count,
                CompletedTrips = completedTrips,
                PlannedTrips = plannedTrips,
                ReviewCount = reviewCount,
                AchievementCount = user["earnedAchievements"].AsBsonArray.Count
            };
        }

        /// <summary>Builds an embedded home city document.</summary>
        private async Task<BsonDocument> GetEmbeddedCityAsync(int cityId)
        {
            BsonDocument? city = await _cities.Find(_session, Builders<BsonDocument>.Filter.Eq("_id", cityId.ToString())).FirstOrDefaultAsync();

            if (city is null)
            {
                throw new InvalidOperationException($"City with ID {cityId} was not found.");
            }

            BsonDocument country = city["country"].AsBsonDocument;
            BsonDocument continent = country["continent"].AsBsonDocument;

            return new BsonDocument
            {
                { "cityId", city["_id"] },
                { "name", city["name"] },
                { "country", new BsonDocument
                {
                    { "countryId", country["_id"] },
                    { "name", country["name"] },
                    {"continent", new BsonDocument
                     {
                        { "continentId", continent["_id"] },
                        { "name", continent["name"] }
                    }
                }
            }}};
        }

        /// <summary>Updates embedded user names in an array.</summary>
        private async Task UpdateEmbeddedUserNamesAsync(IMongoCollection<BsonDocument> collection, string arrayField, string referencePath, string userId, string firstName, string lastName)
        {
            string prefix = string.IsNullOrEmpty(referencePath) ? "" : referencePath + ".";

            var filter = Builders<BsonDocument>.Filter.Eq($"{arrayField}.{prefix}userId", userId);

            var update = Builders<BsonDocument>.Update.Set($"{arrayField}.$[item].{prefix}firstName", firstName).Set($"{arrayField}.$[item].{prefix}lastName", lastName);

            var options = new UpdateOptions
            {
                ArrayFilters = new List<ArrayFilterDefinition>
                {
                    new BsonDocumentArrayFilterDefinition<BsonDocument>(new BsonDocument($"item.{prefix}userId", userId))
                }
            };

            await collection.UpdateManyAsync(_session, filter, update, options);
        }
    }
}