using MongoDB.Bson;
using MongoDB.Driver;
using TravelApp.BusinessLogic.DTOs.Activities;
using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Activities;

namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Implements database operations for activities using MongoDB.</summary>
    public class MongoActivitiesRepository : IActivitiesRepository
    {
        private readonly IMongoCollection<BsonDocument> _activities;
        private readonly IMongoCollection<BsonDocument> _cities;
        private readonly IMongoCollection<BsonDocument> _trips;
        private readonly IClientSessionHandle _session;
        private readonly MongoIdGenerator _idGenerator;

        /// <summary>Initializes a new instance of the MongoActivitiesRepository class.</summary>
        public MongoActivitiesRepository(IMongoDatabase database, IClientSessionHandle session, MongoIdGenerator idGenerator)
        {
            _activities = database.GetCollection<BsonDocument>("activities");
            _cities = database.GetCollection<BsonDocument>("cities");
            _trips = database.GetCollection<BsonDocument>("trips");

            _session = session;
            _idGenerator = idGenerator;
        }

        #region Create - Activities

        /// <inheritdoc />
        public async Task CreateActivityAsync(Activity activity, int cityId)
        {
            BsonDocument location = await GetLocationAsync(cityId);

            activity.Id = await _idGenerator.GetNextIdAsync("activities");

            string activityId = activity.Id.ToString();

            BsonDocument document = new()
            {
                { "_id", activityId },
                { "name", activity.Name },
                { "description", activity.Description },
                { "location", location }
            };

            await _activities.InsertOneAsync(_session, document);

            // Tilføjer en reference til aktiviteten i byen.
            await _cities.UpdateOneAsync(
                _session,
                Builders<BsonDocument>.Filter.Eq("_id", cityId.ToString()),
                Builders<BsonDocument>.Update.AddToSet(
                    "activities",
                    new BsonDocument("activityId", activityId)));
        }

        #endregion

        #region Read - All Activities

        /// <inheritdoc />
        public async Task<PagedResultDTO<ActivityDTO>> GetActivitiesAsync(int? cityId, int pageNumber, int pageSize)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Empty;

            if (cityId.HasValue)
            {
                filter = Builders<BsonDocument>.Filter.Eq("location.city.cityId", cityId.Value.ToString());
            }

            long totalCount = await _activities.CountDocumentsAsync(_session, filter);

            List<BsonDocument> activities = await _activities
                .Find(_session, filter, new FindOptions
                {
                    Collation = new Collation("en", numericOrdering: true)
                })
                .Sort(Builders<BsonDocument>.Sort
                    .Descending("name")
                    .Descending("_id"))
                .Skip((pageNumber - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();

            List<ActivityDTO> items = activities
                .Select(MapToDto)
                .ToList();

            return new PagedResultDTO<ActivityDTO>
            {
                Items = items,
                TotalCount = checked((int)totalCount),
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        #endregion

        #region Read - By-ID Activities

        /// <inheritdoc />
        public async Task<ActivityDTO?> GetActivityByIdAsync(int activityId)
        {
            BsonDocument? activity = await _activities
                .Find(_session, Builders<BsonDocument>.Filter.Eq(
                    "_id", activityId.ToString()))
                .FirstOrDefaultAsync();

            return activity is null ? null : MapToDto(activity);
        }

        #endregion

        #region Update - Activities

        /// <inheritdoc />
        public async Task<bool> UpdateActivityAsync(UpdateActivityDTO activityToUpdate)
        {
            string activityId = activityToUpdate.Id.ToString();

            var filter = Builders<BsonDocument>.Filter.Eq(
                "_id", activityId);

            BsonDocument? activity = await _activities
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            if (activity is null)
            {
                return false;
            }

            string oldCityId = activity["location"]["city"]["cityId"].AsString;

            string newCityId = activityToUpdate.CityId.ToString();

            BsonDocument location = await GetLocationAsync(activityToUpdate.CityId);

            string name = activityToUpdate.Name
                ?? activity["name"].AsString;

            string description = activityToUpdate.Description
                ?? activity["description"].AsString;

            var update = Builders<BsonDocument>.Update
                .Set("name", name)
                .Set("description", description)
                .Set("location", location);

            await _activities.UpdateOneAsync(
                _session, filter, update);

            // Opdaterer byernes referencer, hvis aktiviteten flyttes.
            if (oldCityId != newCityId)
            {
                await RemoveCityReferenceAsync(oldCityId, activityId);

                await _cities.UpdateOneAsync(
                    _session,
                    Builders<BsonDocument>.Filter.Eq("_id", newCityId),
                    Builders<BsonDocument>.Update.AddToSet(
                        "activities",
                        new BsonDocument("activityId", activityId)));
            }

            // Opdaterer aktivitetens indlejrede oplysninger i trips.
            var tripFilter = Builders<BsonDocument>.Filter.Eq(
                "activities.activityId", activityId);

            var tripUpdate = Builders<BsonDocument>.Update
                .Set("activities.$[activity].name", name)
                .Set("activities.$[activity].description", description)
                .Set("activities.$[activity].location", location);

            var options = new UpdateOptions
            {
                ArrayFilters = new List<ArrayFilterDefinition>
                {
                    new BsonDocumentArrayFilterDefinition<BsonDocument>(new BsonDocument("activity.activityId", activityId))
                }
            };

            await _trips.UpdateManyAsync(_session, tripFilter, tripUpdate, options);

            return true;
        }

        #endregion

        #region Delete - Activities

        /// <inheritdoc />
        public async Task DeleteAsync(int activityId)
        {
            string id = activityId.ToString();

            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);

            BsonDocument? activity = await _activities
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            if (activity is null)
            {
                throw new InvalidOperationException(
                    $"Activity with ID {activityId} was not found.");
            }

            // Forhindrer sletning af aktiviteter, der anvendes i trips.
            long tripCount = await _trips.CountDocumentsAsync(
                _session,
                Builders<BsonDocument>.Filter.Eq(
                    "activities.activityId", id));

            if (tripCount > 0)
            {
                throw new InvalidOperationException(
                    $"Activity with ID {activityId} is used by a trip.");
            }

            string cityId = activity["location"]
                ["city"]["cityId"].AsString;

            await RemoveCityReferenceAsync(cityId, id);

            await _activities.DeleteOneAsync(_session, filter);
        }

        #endregion

        #region Helper methods

        private static ActivityDTO MapToDto(BsonDocument activity)
        {
            return new ActivityDTO
            {
                Id = int.Parse(activity["_id"].AsString),
                CityId = int.Parse(
                    activity["location"]["city"]["cityId"].AsString),
                Name = activity["name"].AsString,
                Description = activity["description"].AsString
            };
        }

        private async Task<BsonDocument> GetLocationAsync(int cityId)
        {
            BsonDocument? city = await _cities
                .Find(_session, Builders<BsonDocument>.Filter.Eq(
                    "_id", cityId.ToString()))
                .FirstOrDefaultAsync();

            if (city is null)
            {
                throw new InvalidOperationException(
                    $"City with ID {cityId} was not found.");
            }

            BsonDocument country = city["country"].AsBsonDocument;
            BsonDocument continent = country["continent"].AsBsonDocument;

            return new BsonDocument
            {
                {
                    "city", new BsonDocument
                    {
                        { "cityId", city["_id"] },
                        { "name", city["name"] },
                        {
                            "country", new BsonDocument
                            {
                                { "countryId", country["_id"] },
                                { "name", country["name"] },
                                {
                                    "continent", new BsonDocument
                                    {
                                        { "continentId", continent["_id"] },
                                        { "name", continent["name"] }
                                    }
                                }
                            }
                        }
                    }
                }
            };
        }

        private async Task RemoveCityReferenceAsync(
            string cityId, string activityId)
        {
            await _cities.UpdateOneAsync(
                _session,
                Builders<BsonDocument>.Filter.Eq("_id", cityId),
                Builders<BsonDocument>.Update.PullFilter<BsonDocument>(
                    "activities",
                    new BsonDocument("activityId", activityId)));
        }
        #endregion
    }
}