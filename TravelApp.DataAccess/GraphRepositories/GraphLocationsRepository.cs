using Neo4j.Driver;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Locations;
using TravelApp.DataAccess.GraphRepositories.Transaction;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>Implements database operations for locations using Neo4j.</summary>
    public class GraphLocationsRepository : ILocationsRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>Initializes a new instance of the GraphLocationsRepository class.</summary>
        /// <param name="transaction">The shared Neo4j transaction.</param>
        public GraphLocationsRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        #region Existence Checks
        /// <inheritdoc />
        public async Task<bool> CityExistsAsync(int cityId)
        {
            const string query = """
            RETURN EXISTS {
                MATCH (:City {id: $cityId})
            } AS CityExists
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { cityId });

            return records.Single()["CityExists"].As<bool>();
        }

        /// <inheritdoc />
        public async Task<bool> CountryExistsAsync(int countryId)
        {
            const string query = """
            RETURN EXISTS {
                MATCH (:Country {id: $countryId})
            } AS CountryExists
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { countryId });

            return records.Single()["CountryExists"].As<bool>();
        }

        #endregion

        #region Get City methods

        /// <inheritdoc />
        public async Task<CityDTO?> GetCityAsync(int cityId)
        {
            const string query = """
            MATCH (city:City {id: $cityId})
                  -[:In_Country]->(country:Country)

            RETURN city.id AS Id,
                   city.Name AS Name,
                   country.id AS CountryId
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { cityId });

            IRecord? record = records.SingleOrDefault();

            return record is null
                ? null
                : MapCityDTO(record);
        }

        /// <inheritdoc />
        public async Task<List<CityDTO>> GetCitiesAsync(GetCitiesFilterDTO filter)
        {
            const string query = """
            MATCH (city:City)-[:In_Country]->(country:Country)

            WHERE ($countryId IS NULL OR country.id = $countryId)
              AND ($search IS NULL OR
                   toLower(city.Name) CONTAINS toLower($search))

            RETURN city.id AS Id,
                   city.Name AS Name,
                   country.id AS CountryId
            """;

            string orderBy = filter.Descending
                ? "ORDER BY Name DESC, Id ASC"
                : "ORDER BY Name ASC, Id ASC";

            List<IRecord> records = await _transaction.QueryAsync(
                query + "\n" + orderBy,
                new
                {
                    countryId = filter.CountryId,
                    search = filter.Search
                });

            return records.Select(MapCityDTO).ToList();
        }

        /// <inheritdoc />
        public async Task<City?> GetCityByIdAsync(int cityId)
        {
            const string query = """
            MATCH (city:City {id: $cityId})
                  -[:In_Country]->(country:Country)

            RETURN city.id AS Id,
                   city.Name AS Name,
                   country.id AS CountryId,
                   country.Name AS CountryName
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { cityId });

            IRecord? record = records.SingleOrDefault();

            if (record is null)
            {
                return null;
            }

            return record is null 
                ? null 
                : MapCity(record);
        }

        /// <inheritdoc />
        public async Task<DestinationStatsView?> GetCityStatsAsync(int cityId)
        {
            const string query = """
            MATCH (city:City {id: $cityId})
                  -[:In_Country]->(country:Country)
                  -[:In_Continent]->(continent:Continent)

            OPTIONAL MATCH (review:Review)-[:Reviews]->(trip:Trip)
                  -[:Has_Stops]->(city)

            WITH DISTINCT city, country, continent, review

            WITH city, country, continent,
                 round(avg(review.Stars), 1) AS AvgStars

            RETURN city.id AS CityId,
                   city.Name AS City,
                   country.Name AS Country,
                   continent.Name AS Continent,
                   AvgStars,

                   COUNT {
                       MATCH (trip:Trip)-[:Has_Stops]->(city)
                   } AS TripCount,

                   COUNT {
                       MATCH (trip:Trip)-[:Has_Stops]->(city)
                       WHERE trip.IsCompleted = true
                   } AS CompletedTripCount,

                   COUNT {
                       MATCH (activity:Activity)-[:Takes_Place_In]->(city)
                       RETURN DISTINCT activity
                   } AS ActivityCount
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { cityId });

            IRecord? record = records.SingleOrDefault();

            return record is null ? null : MapCityStats(record);
        }
        #endregion

        #region Get Country and Continent methods

        /// <inheritdoc />
        public async Task<List<CountryDTO>> GetCountriesAsync(int? continentId)
        {
            const string query = """
            MATCH (country:Country)
                  -[:In_Continent]->(continent:Continent)

            WHERE $continentId IS NULL
               OR continent.id = $continentId

            RETURN country.id AS Id,
                   country.Name AS Name,
                   continent.id AS ContinentId

            ORDER BY Name ASC
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { continentId });

            return records.Select(MapCountryDTO).ToList();
        }

        /// <inheritdoc />
        public async Task<List<ContinentDTO>> GetContinentsAsync()
        {
            const string query = """
            MATCH (continent:Continent)

            RETURN continent.id AS Id,
                   continent.Name AS Name

            ORDER BY Name ASC
            """;

            List<IRecord> records = await _transaction.QueryAsync(query);

            return records.Select(MapContinentDTO).ToList();
        }
        #endregion

        /// <inheritdoc />
        public async Task CreateCityAsync(City city, int countryId)
        {
            const string query = """
            MATCH (country:Country {id: $countryId})
            MATCH (sequence:IdSequence {name: 'City'})

            SET sequence.value = sequence.value + 1

            CREATE (city:City {
                id: sequence.value,
                Name: $name,
                Country_Id: $countryId
            })

            CREATE (city)-[:In_Country]->(country)

            RETURN city.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query,
                new
                {
                    countryId,
                    name = city.Name
                });

            if (records.Count != 1)
            {
                throw new InvalidOperationException("City creation failed. Check the country and ID sequence.");
            }

            city.Id = records.Single()["Id"].As<int>();
        }

        #region Private Mapping Methods

        private static CityDTO MapCityDTO(IRecord record)
        {
            return new CityDTO
            {
                Id = record["Id"].As<int>(),
                Name = record["Name"].As<string>(),
                CountryId = record["CountryId"].As<int>()
            };
        }

        private static City MapCity(IRecord record)
        {
            return new City
            {
                Id = record["Id"].As<int>(),
                Name = record["Name"].As<string>(),

                Country = new Country
                {
                    Id = record["CountryId"].As<int>(),
                    Name = record["CountryName"].As<string>()
                }
            };
        }

        private static DestinationStatsView MapCityStats(IRecord record)
        {
            return new DestinationStatsView
            {
                CityId = record["CityId"].As<int>(),
                City = record["City"].As<string>(),
                Country = record["Country"].As<string>(),
                Continent = record["Continent"].As<string>(),
                TripCount = record["TripCount"].As<int>(),
                CompletedTripCount = record["CompletedTripCount"].As<int>(),
                ActivityCount = record["ActivityCount"].As<int>(),
                AvgStars = record["AvgStars"] is null
                    ? default
                    : Convert.ToDecimal(record["AvgStars"].As<double>())
            };
        }

        private static CountryDTO MapCountryDTO(IRecord record)
        {
            return new CountryDTO
            {
                Id = record["Id"].As<int>(),
                Name = record["Name"].As<string>(),
                ContinentId = record["ContinentId"].As<int>()
            };
        }

        private static ContinentDTO MapContinentDTO(IRecord record)
        {
            return new ContinentDTO
            {
                Id = record["Id"].As<int>(),
                Name = record["Name"].As<string>()
            };
        }
        #endregion
    }
}
