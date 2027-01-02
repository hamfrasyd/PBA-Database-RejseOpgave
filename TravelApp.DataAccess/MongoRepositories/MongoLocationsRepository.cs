using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Locations;

namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Implements database operations for locations using MongoDB.</summary>
    public class MongoLocationsRepository : ILocationsRepository
    {
        private readonly IMongoCollection<BsonDocument> _cities;
        private readonly IMongoCollection<BsonDocument> _trips;
        private readonly IMongoCollection<BsonDocument> _activities;
        private readonly IClientSessionHandle _session;
        private readonly MongoIdGenerator _idGenerator;

        /// <summary>Initializes a new instance of the MongoLocationsRepository class.</summary>
        public MongoLocationsRepository(IMongoDatabase database, IClientSessionHandle session, MongoIdGenerator idGenerator)
        {
            _cities = database.GetCollection<BsonDocument>("cities");
            _trips = database.GetCollection<BsonDocument>("trips");
            _activities = database.GetCollection<BsonDocument>("activities");

            _session = session;
            _idGenerator = idGenerator;
        }

        #region Existence Checks 
        /// <inheritdoc />
        public async Task<bool> CityExistsAsync(int cityId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", cityId.ToString());

            bool cityExists = await _cities
                .Find(_session, filter)
                .AnyAsync();

            return cityExists;
        }

        /// <inheritdoc />
        public async Task<bool> CountryExistsAsync(int countryId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", countryId.ToString());

            bool countryExists = await _cities
                .Find(_session, filter)
                .AnyAsync();

            return countryExists;
        }
        #endregion


        #region Get City methods
        /// <inheritdoc />
        public async Task<CityDTO?> GetCityAsync(int cityId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", cityId.ToString());

            BsonDocument? city = await _cities
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            return city is null 
                ? null 
                : MapCityDTO(city);
        }

        /// <inheritdoc />
        public async Task<City?> GetCityByIdAsync(int cityId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", cityId.ToString());

            BsonDocument? city = await _cities
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            return city is null 
                ? null 
                : MapCity(city);
        }

        /// <inheritdoc />
        public async Task<List<CityDTO>> GetCitiesAsync(GetCitiesFilterDTO filter)
        {
            FilterDefinition<BsonDocument> cityFilter = Builders<BsonDocument>.Filter.Empty;

            if (filter.CountryId.HasValue)
            {
                cityFilter = Builders<BsonDocument>.Filter.Eq("country._id", filter.CountryId.Value.ToString());
            }

            if (filter.Search is not null)
            {
                FilterDefinition<BsonDocument> searchFilter =Builders<BsonDocument>.Filter.Regex(
                        "name",
                        new BsonRegularExpression(Regex.Escape(filter.Search), "i"));

                cityFilter = Builders<BsonDocument>.Filter.And(cityFilter, searchFilter);
            }

            SortDefinition<BsonDocument> sort = filter.Descending
                ? Builders<BsonDocument>.Sort.Descending("name").Ascending("_id")
                : Builders<BsonDocument>.Sort.Ascending("name").Ascending("_id");

            List<BsonDocument> cities = await _cities
                .Find(_session, cityFilter, new FindOptions
                {
                    Collation = new Collation("en", numericOrdering: true)
                })
                .Sort(sort)
                .ToListAsync();

            return cities.Select(MapCityDTO).ToList();
        }

        /// <inheritdoc />
        public async Task<DestinationStatsView?> GetCityStatsAsync(int cityId)
        {
            string id = cityId.ToString();

            BsonDocument? city = await _cities
                .Find(_session, Builders<BsonDocument>.Filter.Eq("_id", id))
                .FirstOrDefaultAsync();

            if (city is null)
            {
                return null;
            }

            List<BsonDocument> trips = await _trips
                .Find(_session, Builders<BsonDocument>.Filter.Eq("destinations.city.cityId", id))
                .ToListAsync();

            int tripCount = 0;
            int completedTripCount = 0;

            List<decimal> ratings = new List<decimal>();

            foreach (BsonDocument trip in trips)
            {
                int destinationCount = trip["destinations"].AsBsonArray
                    .Count(destination => destination["city"]["cityId"].AsString == id);

                tripCount += destinationCount;

                if (trip["isCompleted"].AsBoolean)
                {
                    completedTripCount += destinationCount;
                }

                foreach (BsonValue review in trip["reviews"].AsBsonArray)
                {
                    ratings.Add(review["rating"].AsInt32);
                }
            }

            long activityCount = await _activities.CountDocumentsAsync(
                _session,
                Builders<BsonDocument>.Filter.Eq("location.city.cityId", id));

            return new DestinationStatsView
            {
                CityId = cityId,
                City = city["name"].AsString,
                Country = city["country"]["name"].AsString,
                Continent = city["country"]["continent"]["name"].AsString,
                TripCount = tripCount,
                CompletedTripCount = completedTripCount,
                ActivityCount = checked((int)activityCount),
                AvgStars = ratings.Count == 0
                    ? null
                    : Math.Round(ratings.Average(), 1, MidpointRounding.AwayFromZero)
            };
        }
        #endregion

        #region Get Country and Continent methods
        /// <inheritdoc />
        public async Task<List<CountryDTO>> GetCountriesAsync(int? continentId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Empty;

            if (continentId.HasValue)
            {
                filter = Builders<BsonDocument>.Filter.Eq("country.continent._id", continentId.Value.ToString());
            }

            List<BsonDocument> cities = await _cities
                .Find(_session, filter)
                .Project(Builders<BsonDocument>.Projection.Include("country"))
                .ToListAsync();

            return cities
                .Select(city => city["country"].AsBsonDocument)
                .DistinctBy(country => country["_id"].AsString)
                .Select(MapCountryDTO)
                .OrderBy(country => country.Name)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<List<ContinentDTO>> GetContinentsAsync()
        {
            List<BsonDocument> cities = await _cities
                .Find(_session, Builders<BsonDocument>.Filter.Empty)
                .Project(Builders<BsonDocument>.Projection.Include("country.continent"))
                .ToListAsync();

            return cities
                .Select(city => city["country"]["continent"].AsBsonDocument)
                .DistinctBy(continent => continent["_id"].AsString)
                .Select(MapContinentDTO)
                .OrderBy(continent => continent.Name)
                .ToList();
        }
        #endregion

        /// <inheritdoc />
        public async Task CreateCityAsync(City city, int countryId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("country._id", countryId.ToString());

            BsonDocument? existingCity = await _cities
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            if (existingCity is null)
            {
                throw new InvalidOperationException($"Country with ID {countryId} was not found.");
            }

            city.Id = await _idGenerator.GetNextIdAsync("cities");

            BsonDocument document = new BsonDocument
            {
                { "_id", city.Id.ToString() },
                { "name", city.Name },
                { "country", existingCity["country"].AsBsonDocument },
                { "activities", new BsonArray() }
            };

            await _cities.InsertOneAsync(_session, document);
        }

        #region Private Mapping Methods
        private static CityDTO MapCityDTO(BsonDocument city)
        {
            return new CityDTO
            {
                Id = int.Parse(city["_id"].AsString),
                Name = city["name"].AsString,
                CountryId = int.Parse(city["country"]["_id"].AsString)
            };
        }

        private static City MapCity(BsonDocument city)
        {
            BsonDocument country = city["country"].AsBsonDocument;

            return new City
            {
                Id = int.Parse(city["_id"].AsString),
                Name = city["name"].AsString,

                Country = new Country
                {
                    Id = int.Parse(country["_id"].AsString),
                    Name = country["name"].AsString
                }
            };
        }

        private static CountryDTO MapCountryDTO(BsonDocument country)
        {
            return new CountryDTO
            {
                Id = int.Parse(country["_id"].AsString),
                Name = country["name"].AsString,
                ContinentId = int.Parse(country["continent"]["_id"].AsString)
            };
        }

        private static ContinentDTO MapContinentDTO(BsonDocument continent)
        {
            return new ContinentDTO
            {
                Id = int.Parse(continent["_id"].AsString),
                Name = continent["name"].AsString
            };
        }
        #endregion
    }
}
