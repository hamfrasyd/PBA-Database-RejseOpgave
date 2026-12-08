using Neo4j.Driver;
using System;
using System.Collections.Generic;
using System.Text;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Locations;
using TravelApp.DataAccess.GraphRepositories.Transaction;

namespace TravelApp.DataAccess.GraphRepositories
{
    public class GraphLocationsRepository : ILocationsRepository
    {
        private readonly GraphTransaction _transaction;

        public GraphLocationsRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        /// <inheritdoc />
        public async Task<bool> CityExistsAsync(int cityId)
        {
            const string query = """
            MATCH (city:City {id: $cityId})
            RETURN count(city) > 0 AS Exists
            """;

            List<IRecord> records =
                await _transaction.QueryAsync(query, new { cityId });

            return records.Single()["Exists"].As<bool>();
        }

        public Task<bool> CountryExistsAsync(int countryId)
        {
            throw new NotImplementedException();
        }

        public Task CreateCityAsync(City city, int countryId)
        {
            throw new NotImplementedException();
        }

        public Task<List<CityDTO>> GetCitiesAsync(GetCitiesFilterDTO filter)
        {
            throw new NotImplementedException();
        }

        public Task<CityDTO?> GetCityAsync(int cityId)
        {
            throw new NotImplementedException();
        }

        public Task<City?> GetCityByIdAsync(int cityId)
        {
            throw new NotImplementedException();
        }

        public Task<DestinationStatsView?> GetCityStatsAsync(int cityId)
        {
            throw new NotImplementedException();
        }

        public Task<List<ContinentDTO>> GetContinentsAsync()
        {
            throw new NotImplementedException();
        }

        public Task<List<CountryDTO>> GetCountriesAsync(int? continentId)
        {
            throw new NotImplementedException();
        }
    }
}
