using Neo4j.Driver;
using TravelApp.DataAccess.GraphRepositories.Transaction;
using TravelApp.BusinessLogic.Models.Users;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.DTOs.Users;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>Implements database operations for users using Neo4j.</summary>
    public class GraphUserRepository : IUserRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>Initializes a new instance of the GraphUserRepository class.</summary>
        public GraphUserRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        /// <summary>Checks whether a user exists.</summary>
        public async Task<bool> UserExistsAsync(int userId)
        {
            const string query = """
                RETURN EXISTS {MATCH (:User {id: $userId})} AS UserExists
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { userId });

            return records.Single()["UserExists"].As<bool>();
        }

        /// <summary>Retrieves a user by their identifier.</summary>
        public async Task<TravelUser?> GetByIdAsync(int userId)
        {
            const string query = """
                MATCH (user:User {id: $userId})

                RETURN user.id AS Id,
                    user.FirstName AS FirstName,
                    user.LastName AS LastName,
                    user.Birthday AS Birthday,
                    user.IsPrivate AS IsPrivate,
                    user.CreatedAt AS CreatedAt
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { userId });

            IRecord? record = records.SingleOrDefault();

            if (record is null)
            {
                return null;
            }

            LocalDate birthday = record["Birthday"].As<LocalDate>();

            return new TravelUser
            {
                Id = record["Id"].As<int>(),
                FirstName = record["FirstName"].As<string>(),
                LastName = record["LastName"].As<string>(),
                Birthday = new DateOnly(birthday.Year, birthday.Month, birthday.Day),
                IsPrivate = record["IsPrivate"].As<bool>(),
                CreatedAt = record["CreatedAt"].As<LocalDateTime>().ToDateTime()
            };
        }

        /// <summary>Retrieves countries visited by a user on completed trips.</summary>
        public async Task<List<VisitedCountryDTO>> GetVisitedCountriesAsync(int userId)
        {
            const string query = """
                MATCH (user:User {id: $userId})
                    -[:Participates_In]->(trip:Trip)
                    -[:Has_Stops]->(city:City)
                    -[:In_Country]->(country:Country)
                    -[:In_Continent]->(continent:Continent)

                WHERE trip.IsCompleted = true

                RETURN DISTINCT 
                    country.id AS Id, 
                    continent.id AS ContinentId, 
                    country.Name AS Name

                ORDER BY Name
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { userId });

            List<VisitedCountryDTO> result = records.Select(record => new VisitedCountryDTO
                {
                    Id = record["Id"].As<int>(),
                    ContinentId = record["ContinentId"].As<int>(),
                    Name = record["Name"].As<string>()
                }).ToList();

            return result;
        }

        /// <summary>Retrieves a detailed user profile by its identifier.</summary>
        public async Task<UserProfileView?> GetProfileAsync(int userId)
        {
            const string query = """
                MATCH (user:User {id: $userId})
                    -[:Lives_In]->(city:City)
                    -[:In_Country]->(country:Country)

                RETURN user.id AS UserId,
                    user.FirstName + ' ' + user.LastName AS FullName,
                    user.Birthday AS Birthday,
                    city.Name AS HomeCity,
                    country.Name AS HomeCountry,
                    user.IsPrivate AS IsPrivate,
                    user.CreatedAt AS MemberSince,

                COUNT {
                    MATCH (user)-[:Friend_With]-(:User)
                } AS FriendCount,

                COUNT {
                    MATCH (user)-[:Participates_In]->(trip:Trip)
                    WHERE trip.IsCompleted = true
                } AS CompletedTrips,

                COUNT {
                    MATCH (user)-[:Participates_In]->(trip:Trip)
                    WHERE trip.IsCompleted = false
                } AS PlannedTrips,

                COUNT {
                    MATCH (user)-[:Wrote]->(:Review)
                } AS ReviewCount,

                COUNT {
                    MATCH (user)-[:Earned]->(:Achievement)
                } AS AchievementCount
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { userId });

            IRecord? record = records.SingleOrDefault();

            return record is null ? null : MapProfile(record);
        }

        /// <summary>Retrieves user profiles matching the search options.</summary>
        public async Task<List<UserProfileView>> GetProfilesAsync(UserProfileSearchDTO profileSearch)
        {
            const string query = """
                MATCH (user:User)
                    -[:Lives_In]->(city:City)
                    -[:In_Country]->(country:Country)

                WHERE ($includePrivateProfiles OR user.IsPrivate = false OR user.id = $currentUserId)
                AND ($search IS NULL OR toLower(user.FirstName + ' ' + user.LastName)
                CONTAINS toLower($search))

                RETURN user.id AS UserId,
                    user.FirstName + ' ' + user.LastName AS FullName,
                    user.Birthday AS Birthday,
                    city.Name AS HomeCity,
                    country.Name AS HomeCountry,
                    user.IsPrivate AS IsPrivate,
                    user.CreatedAt AS MemberSince,

                COUNT {
                    MATCH (user)-[:Friend_With]-(:User)
                } AS FriendCount,

                COUNT {
                    MATCH (user)-[:Participates_In]->(trip:Trip)
                    WHERE trip.IsCompleted = true
                } AS CompletedTrips,

                COUNT {
                    MATCH (user)-[:Participates_In]->(trip:Trip)
                    WHERE trip.IsCompleted = false
                } AS PlannedTrips,

                COUNT {
                    MATCH (user)-[:Wrote]->(:Review)
                } AS ReviewCount,

                COUNT {
                    MATCH (user)-[:Earned]->(:Achievement)
                } AS AchievementCount
                """;

            string orderBy = profileSearch.Descending ? "ORDER BY UserId DESC" : "ORDER BY UserId ASC";

            string? search = string.IsNullOrWhiteSpace(profileSearch.Search) ? null : profileSearch.Search;

            List<IRecord> records = await _transaction.QueryAsync(query + "\n" + orderBy, new
                {
                    includePrivateProfiles = profileSearch.IncludePrivateProfiles,
                    currentUserId = profileSearch.CurrentUserId,
                    search
                });

            return records.Select(MapProfile).ToList();
        }

        /// <summary>Updates a user's basic information and home city.</summary>
        public async Task<bool> UpdateUserAsync(UserBasicInfoDto userToUpdate)
        {
            const string query = """
                MATCH (user:User {id: $userId})
                MATCH (city:City {id: $cityId})

                SET user.FirstName = coalesce($firstName, user.FirstName),
                    user.LastName = coalesce($lastName, user.LastName),
                    user.IsPrivate = coalesce($isPrivate, user.IsPrivate),
                    user.City_Id = $cityId

                WITH user, city

                OPTIONAL MATCH (user)-[oldHome:Lives_In]->(:City)

                DELETE oldHome

                WITH DISTINCT user, city

                MERGE (user)-[:Lives_In]->(city)

                RETURN user.id AS Id
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new
                {
                    userId = userToUpdate.Id,
                    cityId = userToUpdate.CityId,
                    firstName = string.IsNullOrEmpty(userToUpdate.FirstName) ? null : userToUpdate.FirstName,
                    lastName = string.IsNullOrEmpty(userToUpdate.LastName) ? null : userToUpdate.LastName,
                    isPrivate = userToUpdate.IsPrivate
                });

            return records.Count > 0;
        }

        /// <summary>Creates a user and connects them to their home city.</summary>
        public async Task AddAsync(TravelUser user)
        {
            if (user.City is null)
            {
                throw new InvalidOperationException("A home city is required when creating a user.");
            }

            const string query = """
                MATCH (city:City {id: $cityId})
                MATCH (sequence:IdSequence {name: 'User'})

                SET sequence.value = sequence.value + 1

                CREATE (user:User {
                    id: sequence.value,
                    FirstName: $firstName,
                    LastName: $lastName,
                    Birthday: $birthday,
                    IsPrivate: $isPrivate,
                    CreatedAt: $createdAt,
                    City_Id: $cityId
                })

                CREATE (user)-[:Lives_In]->(city)

                RETURN user.id AS Id
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new
                {
                    cityId = user.City.Id,
                    firstName = user.FirstName,
                    lastName = user.LastName,
                    birthday = new LocalDate(user.Birthday.Year, user.Birthday.Month, user.Birthday.Day),
                    isPrivate = user.IsPrivate,
                    createdAt = new LocalDateTime(user.CreatedAt)
                });

            if (records.Count != 1)
            {
                throw new InvalidOperationException("User creation failed. Check the home city and ID sequence.");
            }

            user.Id = records[0]["Id"].As<int>();
        }

        /// <summary>Deletes a user when no blocking references exist.</summary>
        public async Task DeleteAsync(int userId)
        {
            const string checkQuery = """
                MATCH (user:User {id: $userId})

                RETURN (
                    EXISTS {
                        MATCH (user)-[link]-()
                        WHERE NOT (type(link) IN ['Lives_In', 'Participates_In', 'Member_Of', 'Earned'])
                    }
            
                    OR EXISTS {
                        MATCH (:UserAccount {TravelUserId: $userId})}}
                    OR EXISTS {
                        MATCH (:ActivityRecommendation {User_Id: $userId})}
                    ) AS HasBlockingReferences
                """;

            List<IRecord> records = await _transaction.QueryAsync(checkQuery, new { userId });

            IRecord? record = records.SingleOrDefault();

            if (record is null)
            {
                throw new TravelAppNotFoundException($"User with ID {userId} was not found.");
            }

            if (record["HasBlockingReferences"].As<bool>())
            {
                throw new TravelAppConflictException("The user cannot be deleted while referenced by other data.");
            }

            const string deleteQuery = """
                MATCH (user:User {id: $userId})
                DETACH DELETE user
                """;

            await _transaction.QueryAsync(deleteQuery, new { userId });
        }

        /// <summary>Maps a database record to a user profile view.</summary>
        private static UserProfileView MapProfile(IRecord record)
        {
            LocalDate birthdayValue = record["Birthday"].As<LocalDate>();

            DateOnly birthday = new(birthdayValue.Year, birthdayValue.Month, birthdayValue.Day);

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            int age = today.Year - birthday.Year;

            if (birthday.AddYears(age) > today)
            {
                age--;
            }

            return new UserProfileView
            {
                UserId = record["UserId"].As<int>(),
                FullName = record["FullName"].As<string>(),
                Age = age,
                HomeCity = record["HomeCity"].As<string>(),
                HomeCountry = record["HomeCountry"].As<string>(),
                IsPrivate = record["IsPrivate"].As<bool>(),
                MemberSince = record["MemberSince"].As<LocalDateTime>().ToDateTime(),
                FriendCount = record["FriendCount"].As<int>(),
                CompletedTrips = record["CompletedTrips"].As<int>(),
                PlannedTrips = record["PlannedTrips"].As<int>(),
                ReviewCount = record["ReviewCount"].As<int>(),
                AchievementCount = record["AchievementCount"].As<int>()
            };
        }
    }
}