using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Locations.GetCities
{
    /// <summary>Handles the get cities use case.</summary>
    public class GetCitiesHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;

        /// <summary>Initializes a new GetCitiesHandler instance.</summary>
        /// <param name="unitOfWorkFactory">The unit of work factory.</param>
        public GetCitiesHandler(IUnitOfWorkFactory unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
        }

        /// <summary>Retrieves cities.</summary>
        /// <param name="request">The filter and sort options.</param>
        /// <returns>The matching cities.</returns>
        /// <exception cref="TravelAppValidationException">Thrown when the search text is empty.</exception>
        public async Task<PagedResultDTO<GetCitiesResponse>> GetCitiesAsync(GetCitiesRequest request)
        {
            bool paginationIsInvalid = request.PageNumber < 1 || request.PageSize is < 1 or > 100;
            if (paginationIsInvalid)
            {
                throw new TravelAppValidationException("Invalid pagination.");
            }

            bool searchTextIsPresentButEmpty = request.Search is not null && string.IsNullOrWhiteSpace(request.Search);
            if (searchTextIsPresentButEmpty)
            {
                throw new TravelAppValidationException("City search cannot be empty.");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();

            GetCitiesFilterDTO filter = new GetCitiesFilterDTO
            {
                CountryId = request.CountryId,
                Search = request.Search?.Trim(),
                Descending = request.Descending,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };

            PagedResultDTO<CityDTO> citiesFromDb = await unitOfWork.Locations.GetCitiesAsync(filter);

            List<GetCitiesResponse> cities = citiesFromDb.Items.Select(city => new GetCitiesResponse
            {
                Id = city.Id,
                CountryId = city.CountryId,
                Name = city.Name
            }).ToList();

            PagedResultDTO<GetCitiesResponse> citiesPage = new PagedResultDTO<GetCitiesResponse> { Items = cities, TotalCount = citiesFromDb.TotalCount, PageNumber = citiesFromDb.PageNumber, PageSize = citiesFromDb.PageSize };

            return citiesPage;
        }
    }
}
