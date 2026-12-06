using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.DTOs.ExternalLocations;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using Microsoft.EntityFrameworkCore;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Locations;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;

namespace TravelApp.DataAccess.SQLRepositories
{
    /// <summary>Implements database operations for cities, countries, and continents using Entity Framework Core.</summary>
    public class SqlLocationsRepository : ILocationsRepository
    {
        private readonly TravelAppContext _context;

        /// <summary>Initializes a new instance of the <see cref="SqlLocationsRepository"/> class.</summary>
        /// <param name="context">The Entity Framework Core context connected to SQL Server.</param>
        public SqlLocationsRepository(TravelAppContext context)
        {
            _context = context;
        }

        #region Create - Cities

        /// <inheritdoc />
        public async Task CreateCityAsync(City city, int countryId)
        {
            await _context.CityEntities.AddAsync(city);
            _context.Entry(city).Property("CountryId").CurrentValue = countryId;
        }

        #endregion

        public Task<City?> FindExternalCityAsync(int externalCityId)
        {
            Task<City?> externalCity = _context.CityEntities.Include(city => city.Country).ThenInclude(country => country!.Continent).FirstOrDefaultAsync(city => city.ExternalCityId == externalCityId);

            return externalCity;
        }

        public async Task<City> FindOrCreateCityAsync(ImportedCityDTO location)
        {
            City? existing = await FindExternalCityAsync(location.ExternalCityId);
            if (existing is not null)
            {
                return existing;
            }

            bool geographicDataIsMissing = string.IsNullOrWhiteSpace(location.ContinentName) || string.IsNullOrWhiteSpace(location.CountryName) || location.CountryCode.Length != 2;
            if (geographicDataIsMissing)
            {
                throw new TravelAppValidationException("The external city is missing geographic data.");
            }
            Continent? continent = await _context.ContinentEntities.FirstOrDefaultAsync(item => item.Name == location.ContinentName);
            if (continent is null)
            {
                continent = new Continent { Name = location.ContinentName };
                _context.ContinentEntities.Add(continent);
            }
            Country? country = await _context.CountryEntities.FirstOrDefaultAsync(item => item.Alpha2Code == location.CountryCode || (item.Alpha2Code == null && item.Name == location.CountryName));
            if (country is null)
            {
                country = new Country { Name = location.CountryName, Alpha2Code = location.CountryCode, Continent = continent };
                _context.CountryEntities.Add(country);
            }
            else
            {
                country.Alpha2Code = location.CountryCode;
            }
            City? city = await _context.CityEntities.FirstOrDefaultAsync(item => item.ExternalCityId == null && item.Name == location.CityName && item.Country!.Id == country.Id);
            if (city is null)
            {
                city = new City { Name = location.CityName, ExternalCityId = location.ExternalCityId, Country = country };
                _context.CityEntities.Add(city);
            }
            else
            {
                city.ExternalCityId = location.ExternalCityId;
            }
            return city;
        }

        #region Read - All Cities, Countries & Continents

        /// <inheritdoc />
        public async Task<PagedResultDTO<CityDTO>> GetCitiesAsync(GetCitiesFilterDTO filter)
        {
            IQueryable<City> cities = _context.CityEntities.AsNoTracking();

            if (filter.CountryId.HasValue)
            {
                int countryId = filter.CountryId.Value;
                cities = cities.Where(city => EF.Property<int>(city, "CountryId") == countryId);
            }

            if (filter.Search is not null)
            {
                string search = filter.Search;
                cities = cities.Where(city => city.Name.Contains(search));
            }

            IOrderedQueryable<City> orderedCities = filter.Descending
                ? cities.OrderByDescending(city => city.Name).ThenBy(city => city.Id)
                : cities.OrderBy(city => city.Name).ThenBy(city => city.Id);

            int total = await cities.CountAsync();
            List<CityDTO> result = await orderedCities.Skip((filter.PageNumber - 1) * filter.PageSize).Take(filter.PageSize).Select(city => new CityDTO
            {
                Id = city.Id,
                Name = city.Name,
                CountryId = EF.Property<int>(city, "CountryId")
                })
                .ToListAsync();

            PagedResultDTO<CityDTO> page = new PagedResultDTO<CityDTO> { Items = result, TotalCount = total, PageNumber = filter.PageNumber, PageSize = filter.PageSize };

            return page;
        }

        /// <inheritdoc />
        public async Task<List<CountryDTO>> GetCountriesAsync(int? continentId)
        {
            IQueryable<Country> countries = _context.CountryEntities.AsNoTracking();

            if (continentId.HasValue)
            {
                int selectedContinentId = continentId.Value;
                countries = countries.Where(country => EF.Property<int>(country, "ContinentId") == selectedContinentId);
            }

            List<CountryDTO> result = await countries
                .OrderBy(country => country.Name)
                .Select(country => new CountryDTO
                {
                    Id = country.Id,
                    Name = country.Name,
                    ContinentId = EF.Property<int>(country, "ContinentId")
                })
                .ToListAsync();

            return result;
        }

        /// <inheritdoc />
        public async Task<List<ContinentDTO>> GetContinentsAsync()
        {
            List<ContinentDTO> result = await _context.ContinentEntities
                .AsNoTracking()
                .OrderBy(continent => continent.Name)
                .Select(continent => new ContinentDTO
                {
                    Id = continent.Id,
                    Name = continent.Name
                })
                .ToListAsync();

            return result;
        }

        #endregion

        #region Read - By-ID Cities & Stats

        /// <inheritdoc />
        public async Task<CityDTO?> GetCityAsync(int cityId)
        {
            CityDTO? cityData = await _context.CityEntities
                .AsNoTracking()
                .Where(city => city.Id == cityId)
                .Select(city => new CityDTO
                {
                    Id = city.Id,
                    Name = city.Name,
                    CountryId = EF.Property<int>(city, "CountryId")
                })
                .FirstOrDefaultAsync();

            return cityData;
        }

        /// <inheritdoc />
        public async Task<City?> GetCityByIdAsync(int cityId)
        {
            City? matchingCity = await _context.CityEntities
                .Include(city => city.Country)
                .FirstOrDefaultAsync(city => city.Id == cityId);

            return matchingCity;
        }

        /// <inheritdoc />
        public async Task<DestinationStatsView?> GetCityStatsAsync(int cityId)
        {
            DestinationStatsView? cityStats = await _context.DestinationStatsViews
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CityId == cityId);

            return cityStats;
        }

        #endregion

        #region Validation - Cities & Countries

        /// <inheritdoc />
        public async Task<bool> CityExistsAsync(int cityId)
        {
            bool cityExists = await _context.CityEntities.AnyAsync(city => city.Id == cityId);

            return cityExists;
        }

        /// <inheritdoc />
        public async Task<bool> CountryExistsAsync(int countryId)
        {
            bool countryExists = await _context.CountryEntities.AnyAsync(country => country.Id == countryId);

            return countryExists;
        }

        #endregion
    }
}
