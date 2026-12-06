using TravelApp.BusinessLogic.Models.Groups;
using TravelApp.BusinessLogic.Models.Invitations;
using TravelApp.BusinessLogic.Models.Trips;
using Microsoft.EntityFrameworkCore;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.DTOs.Users;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Users;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;

namespace TravelApp.DataAccess.SQLRepositories
{
    /// <summary>Implements database operations for Users using Entity Framework Core.</summary>
    public class SqlUserRepository : IUserRepository
    {
        private readonly TravelAppContext _context;

        /// <summary>Initializes a new instance of the <see cref="SqlUserRepository"/> class.</summary>
        /// <param name="context">The Entity Framework Core context connected to SQL Server.</param>
        public SqlUserRepository(TravelAppContext context)
        {
            _context = context;
        }

        #region Create - Users

        /// <inheritdoc />
        public async Task AddAsync(TravelUser user)
        {
            await _context.TravelUserEntities.AddAsync(user);
        }

        #endregion

        #region Read - All Profiles & VisitedCountries

        /// <inheritdoc />
        public async Task<List<UserProfileView>> GetProfilesAsync(UserProfileSearchDTO profileSearch)
        {
            IQueryable<UserProfileView> profiles = _context.UserProfileViews.AsNoTracking();

            if (profileSearch.IncludePrivateProfiles is false)
            {
                profiles = profiles.Where(profile => profile.IsPrivate == false || profile.UserId == profileSearch.CurrentUserId);
            }

            if (profileSearch.Search is not null)
            {
                string search = profileSearch.Search;

                profiles = profiles.Where(profile => profile.FullName.Contains(search));
            }

            if (profileSearch.Descending)
            {
                profiles = profiles.OrderByDescending(profile => profile.UserId);
            }
            else
            {
                profiles = profiles.OrderBy(profile => profile.UserId);
            }

            List<UserProfileView> result = await profiles.ToListAsync();

            return result;
        }

        /// <inheritdoc />
        public async Task<List<VisitedCountryDTO>> GetVisitedCountriesAsync(int userId, int viewerId, bool isSystemAdmin)
        {
            // The ! only reassures the compiler. These links are always stored, and a missing one is skipped instead of crashing.
            IQueryable<VisitedCountryDTO> visitedCountries = VisibleCompletedTrips(userId, viewerId, isSystemAdmin)
                .SelectMany(trip => trip.TripStops)
                .Select(stop => new VisitedCountryDTO
                {
                    Id = stop.City!.Country!.Id,
                    ContinentId = stop.City.Country.Continent!.Id,
                    Name = stop.City.Country.Name
                });

            List<VisitedCountryDTO> result = await visitedCountries.Distinct().OrderBy(country => country.Name).ToListAsync();

            return result;
        }

        #endregion

        #region Read - By ID

        /// <inheritdoc />
        public async Task<bool> UserExistsAsync(int userId)
        {
            bool userExists = await _context.TravelUserEntities.AsNoTracking().AnyAsync(user => user.Id == userId);

            return userExists;
        }

        /// <inheritdoc />
        public async Task<TravelUser?> GetByIdAsync(int userId)
        {
            TravelUser? entity = await _context.TravelUserEntities.FirstOrDefaultAsync(user => user.Id == userId);

            return entity;
        }

        /// <inheritdoc />
        public async Task<UserProfileView?> GetProfileAsync(int userId)
        {
            UserProfileView? matchingProfile = await _context.UserProfileViews.AsNoTracking().FirstOrDefaultAsync(profile => profile.UserId == userId);

            return matchingProfile;
        }

        #endregion

        #region Update - Users

        /// <inheritdoc />
        public async Task<bool> UpdateUserAsync(UserBasicInfoDto userToUpdate)
        {
            TravelUser? userInDb = await _context.TravelUserEntities.FirstOrDefaultAsync(user => user.Id == userToUpdate.Id);

            if (userInDb is null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(userToUpdate.FirstName) is false)
            {
                userInDb.FirstName = userToUpdate.FirstName;
            }

            if (string.IsNullOrEmpty(userToUpdate.LastName) is false)
            {
                userInDb.LastName = userToUpdate.LastName;
            }

            if (userToUpdate.IsPrivate is not null)
            {
                userInDb.IsPrivate = userToUpdate.IsPrivate.Value;
            }

            _context.Entry(userInDb).Property("CityId").CurrentValue = userToUpdate.CityId;

            return true;
        }

        #endregion

        #region Delete - Users

        /// <inheritdoc />
        public async Task DeleteAsync(int userId)
        {
            TravelUser? user = await _context.TravelUserEntities.FirstOrDefaultAsync(user => user.Id == userId);

            if (user is null)
            {
                throw new TravelAppNotFoundException($"User with ID {userId} was not found.");
            }

            var ownedTrips = await _context.TripParticipantEntities.Where(p => p.User!.Id == userId && p.Role == TripRole.Owner).Select(p => p.Trip!).ToListAsync();
            var ownedGroups = await _context.GroupMembershipEntities.Where(m => m.User!.Id == userId && m.Role == GroupRole.Owner).Select(m => m.Group!).ToListAsync();
            foreach (var trip in ownedTrips)
            {
                bool tripHasAnotherParticipant = await _context.TripParticipantEntities.AnyAsync(p => p.Trip!.Id == trip.Id && p.User!.Id != userId);
                if (tripHasAnotherParticipant)
                {
                    throw new TravelAppConflictException("Transfer ownership of shared trips before deleting the account.");
                }
            }
            foreach (var group in ownedGroups)
            {
                bool groupHasAnotherMember = await _context.GroupMembershipEntities.AnyAsync(m => m.Group!.Id == group.Id && m.User!.Id != userId);
                if (groupHasAnotherMember)
                {
                    throw new TravelAppConflictException("Transfer ownership of shared groups before deleting the account.");
                }
            }
            _context.TripEntities.RemoveRange(ownedTrips);
            _context.TravelGroupEntities.RemoveRange(ownedGroups);
            _context.FriendshipEntities.RemoveRange(await _context.FriendshipEntities.Where(f => f.UserA!.Id == userId || f.UserB!.Id == userId).ToListAsync());
            _context.InviteEntities.RemoveRange(await _context.InviteEntities.Where(i => i.Sender!.Id == userId || i.Receiver!.Id == userId).ToListAsync());
            _context.Set<SocialRequest>().RemoveRange(await _context.Set<SocialRequest>().Where(i => i.SenderId == userId || i.ReceiverId == userId).ToListAsync());
            _context.TravelUserEntities.Remove(user);
        }

        #endregion
        private IQueryable<Trip> VisibleCompletedTrips(int userId, int viewerId, bool isSystemAdmin)
        {
            IQueryable<Trip> completedTrips = _context.TripEntities.AsNoTracking().Where(trip => trip.Status == TripStatus.Completed && trip.TripParticipants.Any(p => p.User!.Id == userId) && (isSystemAdmin || trip.TripParticipants.Any(p => p.User!.Id == viewerId) || (trip.IsPrivate == false && trip.TripParticipants.Any(p => p.Role == TripRole.Owner && p.User!.IsPrivate == false))));

            return completedTrips;
        }

        public async Task<List<CityDTO>> GetVisitedCitiesAsync(int userId, int viewerId, bool isSystemAdmin)
        {
            List<CityDTO> visitedCities = await VisibleCompletedTrips(userId, viewerId, isSystemAdmin).SelectMany(trip => trip.TripStops).Select(stop => new CityDTO { Id = stop.City!.Id, Name = stop.City.Name, CountryId = stop.City.Country!.Id }).Distinct().OrderBy(city => city.Name).ToListAsync();

            return visitedCities;
        }

        public async Task<TravelStatisticsDTO> GetTravelStatisticsAsync(int userId, int viewerId, bool isSystemAdmin)
        {
            IQueryable<Trip> trips = VisibleCompletedTrips(userId, viewerId, isSystemAdmin);
            var stops = trips.SelectMany(trip => trip.TripStops);
            var dates = await trips.Where(trip => trip.StartDate.HasValue && trip.EndDate.HasValue).Select(trip => new { trip.StartDate, trip.EndDate }).ToListAsync();
            TravelStatisticsDTO statistics = new TravelStatisticsDTO
            {
                CompletedTrips = await trips.CountAsync(),
                VisitedCities = await stops.Select(stop => stop.City!.Id).Distinct().CountAsync(),
                VisitedCountries = await stops.Select(stop => stop.City!.Country!.Id).Distinct().CountAsync(),
                VisitedContinents = await stops.Select(stop => stop.City!.Country!.Continent!.Id).Distinct().CountAsync(),
                TravelDays = dates.Sum(trip => (trip.EndDate!.Value.Date - trip.StartDate!.Value.Date).Days + 1)
            };

            return statistics;
        }

        public async Task SetHomeCityAsync(int userId, int cityId)
        {
            TravelUser user = await _context.TravelUserEntities.FindAsync(userId) ?? throw new TravelAppNotFoundException("User not found.");
            _context.Entry(user).Property("CityId").CurrentValue = cityId;
        }
    }
}
