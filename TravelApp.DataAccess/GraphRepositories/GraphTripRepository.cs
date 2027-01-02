using Neo4j.Driver;
using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.DTOs.Trips;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Trips;
using TravelApp.DataAccess.GraphRepositories.Transaction;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>Implements database operations for trips using Neo4j.</summary>
    public class GraphTripRepository : ITripRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>Initializes a new instance of the GraphTripRepository class.</summary>
        public GraphTripRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        #region Read All

        /// <inheritdoc />
        public async Task<PagedResultDTO<TripSummaryDTO>> GetAllSummariesAsync(
            int? countryId, int? continentId, bool? isCompleted, int pageNumber, int pageSize)
        {
            return await GetTripSummariesAsync(null, countryId, continentId, isCompleted, pageNumber, pageSize);
        }

        #endregion

        #region Read All for User

        /// <inheritdoc />
        public async Task<PagedResultDTO<TripSummaryDTO>> GetSummariesByUserAsync(
            int userId, int? countryId, int? continentId, int pageNumber, int pageSize)
        {
            return await GetTripSummariesAsync(userId, countryId, continentId, null, pageNumber, pageSize);
        }

        #endregion

        #region Read By Id

        /// <inheritdoc />
        public async Task<TripDetailsDTO?> GetDetailsAsync(int tripId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})

            RETURN trip.id AS Id,
                   trip.StartDate AS StartDate,
                   trip.EndDate AS EndDate,
                   trip.IsCompleted AS IsCompleted,
                   trip.PlanNotes AS PlanNotes,
                   trip.ExperienceNotes AS ExperienceNotes,

                   [(trip)-[:Has_Stops]->(city:City)
                          -[:In_Country]->(country:Country)
                          -[:In_Continent]->(continent:Continent)
                    | {
                        Id: city.id,
                        City: city.Name,
                        Country: country.Name,
                        Continent: continent.Name
                      }] AS Cities
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId });

            IRecord? record = records.SingleOrDefault();

            return record is null 
                ? null 
                : MapTripDetails(record);
        }

        #endregion

        #region Create

        /// <inheritdoc />
        public async Task CreateTripForUserAsync(Trip trip, int userId)
        {
            const string userQuery = """
            RETURN EXISTS {
                MATCH (:User {id: $userId})
            } AS UserExists
            """;

            List<IRecord> userRecords = await _transaction.QueryAsync(
                userQuery, new { userId });

            if (!userRecords.Single()["UserExists"].As<bool>())
            {
                throw new TravelAppNotFoundException("The user must exist before creating a trip.");
            }

            const string query = """
            MATCH (user:User {id: $userId})
            MATCH (sequence:IdSequence {name: 'Trip'})

            SET sequence.value = sequence.value + 1

            CREATE (trip:Trip {
                id: sequence.value,
                StartDate: $startDate,
                EndDate: $endDate,
                IsCompleted: $isCompleted,
                PlanNotes: $planNotes,
                ExperienceNotes: $experienceNotes
            })

            CREATE (user)-[:Participates_In]->(trip)

            RETURN trip.id AS Id
            """;

            LocalDateTime? startDate = trip.StartDate.HasValue
                ? new LocalDateTime(trip.StartDate.Value)
                : null;

            LocalDateTime? endDate = trip.EndDate.HasValue
                ? new LocalDateTime(trip.EndDate.Value)
                : null;

            List<IRecord> records = await _transaction.QueryAsync(
                query,
                new
                {
                    userId,
                    startDate,
                    endDate,
                    isCompleted = trip.IsCompleted,
                    planNotes = trip.PlanNotes,
                    experienceNotes = trip.ExperienceNotes
                });

            if (records.Count != 1)
            {
                throw new InvalidOperationException("Trip creation failed. Check the user and ID sequence.");
            }

            trip.Id = records.Single()["Id"].As<int>();
        }

        #endregion

        #region Update

        /// <inheritdoc />
        public async Task UpdateAsync(int tripId, UpdateTripDTO update)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})

            SET trip.StartDate = coalesce($startDate, trip.StartDate),
                trip.EndDate = coalesce($endDate, trip.EndDate),
                trip.IsCompleted = coalesce($isCompleted, trip.IsCompleted),
                trip.PlanNotes = coalesce($planNotes, trip.PlanNotes),
                trip.ExperienceNotes = coalesce($experienceNotes, trip.ExperienceNotes)

            RETURN trip.id AS Id
            """;

            LocalDateTime? startDate = update.StartDate.HasValue
                ? new LocalDateTime(update.StartDate.Value)
                : null;

            LocalDateTime? endDate = update.EndDate.HasValue
                ? new LocalDateTime(update.EndDate.Value)
                : null;

            List<IRecord> records = await _transaction.QueryAsync(
                query,
                new
                {
                    tripId,
                    startDate,
                    endDate,
                    isCompleted = update.IsCompleted,
                    planNotes = update.PlanNotes,
                    experienceNotes = update.ExperienceNotes
                });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException($"Trip {tripId} was not found.");
            }
        }

        #endregion

        #region Delete

        /// <inheritdoc />
        public async Task DeleteAsync(int tripId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})

            OPTIONAL MATCH (review:Review)-[:Reviews]->(trip)

            WITH trip, trip.id AS Id,
                 collect(DISTINCT review) AS reviews

            FOREACH (review IN reviews |
                DETACH DELETE review
            )

            DETACH DELETE trip

            RETURN Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException($"Trip {tripId} was not found.");
            }
        }

        #endregion

        #region Stops in Trip

        /// <inheritdoc />
        public async Task AddCityToTripAsync(int tripId, int cityId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})
            MATCH (city:City {id: $cityId})

            CREATE (trip)-[:Has_Stops]->(city)

            RETURN city.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId, cityId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException("Trip or city was not found.");
            }
        }

        /// <inheritdoc />
        public async Task RemoveCityFromTripAsync(int tripId, int cityId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})
                  -[stop:Has_Stops]->(city:City {id: $cityId})

            WITH stop, city
            LIMIT 1

            DELETE stop

            RETURN city.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId, cityId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException("Trip stop was not found.");
            }
        }

        #endregion

        #region Activities in Trip

        /// <inheritdoc />
        public async Task<List<TripActivityDTO>> GetActivitiesnTripAsync(int tripId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})
                  -[:Includes_Activity]->(activity:Activity)
                  -[:Takes_Place_In]->(city:City)

            RETURN activity.id AS Id,
                   city.id AS CityId,
                   activity.Name AS Name,
                   activity.Description AS Description
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { tripId });

            return records.Select(MapTripActivityDTO).ToList();
        }

        /// <inheritdoc />
        public async Task AddActivityToTripAsync(int tripId, int activityId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})
            MATCH (activity:Activity {id: $activityId})

            CREATE (trip)-[:Includes_Activity]->(activity)

            RETURN activity.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId, activityId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException("Trip or activity was not found.");
            }
        }

        /// <inheritdoc />
        public async Task RemoveActivityFromTripAsync(int tripId, int activityId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})
                  -[relation:Includes_Activity]->(activity:Activity {id: $activityId})

            WITH relation, activity
            LIMIT 1

            DELETE relation

            RETURN activity.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId, activityId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException("Trip activity was not found.");
            }
        }

        #endregion

        #region Participants in Trip

        /// <inheritdoc />
        public async Task<List<TripParticipantDTO>> GetParticipantsInTripAsync(int tripId)
        {
            const string query = """
            MATCH (user:User)-[:Participates_In]->(trip:Trip {id: $tripId})

            RETURN user.id AS Id,
                   user.FirstName AS FirstName,
                   user.LastName AS LastName
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId });

            return records.Select(MapTripParticipantDTO).ToList();
        }

        /// <inheritdoc />
        public async Task AddParticipantToTripAsync(int tripId, int userId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})
            MATCH (user:User {id: $userId})

            CREATE (user)-[:Participates_In]->(trip)

            RETURN user.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { tripId, userId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException("Trip or user was not found.");
            }
        }

        /// <inheritdoc />
        public async Task RemoveParticipantFromTripAsync(int tripId, int userId)
        {
            const string query = """
            MATCH (user:User {id: $userId})
                  -[relation:Participates_In]->(trip:Trip {id: $tripId})

            WITH relation, user
            LIMIT 1

            DELETE relation

            RETURN user.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { tripId, userId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException("Trip participant was not found.");
            }
        }

        #endregion

        #region Access and Relations

        /// <inheritdoc />
        public async Task<TripAccessInfoDTO?> GetAccessInfoAsync(int tripId, int userId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})

            RETURN EXISTS {
                MATCH (:User {id: $userId})-[:Participates_In]->(trip)
            } AS IsParticipant
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { tripId, userId });

            IRecord? record = records.SingleOrDefault();

            if (record is null)
            {
                return null;
            }

            return new TripAccessInfoDTO
            {
                IsParticipant = record["IsParticipant"].As<bool>()
            };
        }

        /// <inheritdoc />
        public async Task<TripRelationsDTO?> GetRelationsAsync(int tripId)
        {
            const string query = """
            MATCH (trip:Trip {id: $tripId})

            RETURN [(trip)-[:Has_Stops]->(city:City)
                    | city.id] AS CityIds,

                   [(trip)-[:Includes_Activity]->(activity:Activity)
                          -[:Takes_Place_In]->(city:City)
                    | {Id: activity.id, CityId: city.id}] AS Activities,

                   [(user:User)-[:Participates_In]->(trip)
                    | user.id] AS ParticipantIds
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query, new { tripId });

            IRecord? record = records.SingleOrDefault();

            return record is null 
                ? null 
                : MapTripRelations(record);
        }

        #endregion

        #region Private Helper Methods

        private async Task<PagedResultDTO<TripSummaryDTO>> GetTripSummariesAsync(
            int? userId, int? countryId, int? continentId, bool? isCompleted, 
            int pageNumber, int pageSize)
        {
            if (pageNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNumber));
            }

            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize));
            }

            long skip = (pageNumber - 1L) * pageSize;

            const string filterQuery = """
            MATCH (trip:Trip)

            WHERE ($countryId IS NULL OR EXISTS {
                MATCH (trip)-[:Has_Stops]->(:City)
                            -[:In_Country]->(:Country {id: $countryId})
            })

            AND ($continentId IS NULL OR EXISTS {
                MATCH (trip)-[:Has_Stops]->(:City)
                            -[:In_Country]->(:Country)
                            -[:In_Continent]->(:Continent {id: $continentId})
            })

            AND ($isCompleted IS NULL OR trip.IsCompleted = $isCompleted)

            AND ($userId IS NULL OR EXISTS {
                MATCH (:User {id: $userId})-[:Participates_In]->(trip)
            })
            """;

            string countQuery = filterQuery + "\nRETURN count(trip) AS TotalCount";

            List<IRecord> countRecords = await _transaction.QueryAsync(
                countQuery, new { userId, countryId, continentId, isCompleted });

            int totalCount = countRecords.Single()["TotalCount"].As<int>();

            string query = filterQuery + "\n" + """
            WITH trip

            ORDER BY trip.StartDate IS NULL ASC,
                     trip.StartDate DESC,
                     trip.id DESC

            SKIP $skip
            LIMIT $pageSize

            OPTIONAL MATCH (trip)<-[:Reviews]-(review:Review)

            WITH DISTINCT trip, review

            WITH trip,
                 count(review) AS ReviewCount,
                 coalesce(avg(review.Stars), 0.0) AS AverageStars

            RETURN trip.id AS Id,
                   trip.StartDate AS StartDate,
                   trip.EndDate AS EndDate,
                   trip.IsCompleted AS IsCompleted,
                   trip.PlanNotes AS PlanNotes,
                   trip.ExperienceNotes AS ExperienceNotes,

                   [(trip)-[:Has_Stops]->(city:City)
                    | {Id: city.id, Name: city.Name}] AS Cities,

                   COUNT {
                       MATCH (trip)-[:Includes_Activity]->(:Activity)
                   } AS ActivityCount,

                   COUNT {
                       MATCH (:User)-[:Participates_In]->(trip)
                   } AS ParticipantCount,

                   CASE WHEN trip.IsCompleted = true
                        THEN ReviewCount ELSE 0
                   END AS ReviewCount,

                   CASE WHEN trip.IsCompleted = true
                        THEN AverageStars ELSE 0.0
                   END AS AverageStars

            ORDER BY StartDate IS NULL ASC, StartDate DESC, Id DESC
            """;

            List<IRecord> records = await _transaction.QueryAsync(
                query,
                new
                {
                    userId,
                    countryId,
                    continentId,
                    isCompleted,
                    skip,
                    pageSize
                });

            return new PagedResultDTO<TripSummaryDTO>
            {
                Items = records.Select(MapTripSummary).ToList(),
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }
        #endregion

        #region Private Mapping Methods

        private static TripSummaryDTO MapTripSummary(IRecord record)
        {
            return new TripSummaryDTO
            {
                Id = record["Id"].As<int>(),

                StartDate = record["StartDate"] is null
                    ? null
                    : record["StartDate"].As<LocalDateTime>().ToDateTime(),

                EndDate = record["EndDate"] is null
                    ? null
                    : record["EndDate"].As<LocalDateTime>().ToDateTime(),

                IsCompleted = record["IsCompleted"].As<bool>(),

                PlanNotes = record["PlanNotes"] is null
                    ? null
                    : record["PlanNotes"].As<string>(),

                ExperienceNotes = record["ExperienceNotes"] is null
                    ? null
                    : record["ExperienceNotes"].As<string>(),

                Cities = record["Cities"].As<List<object>>()
                    .Select(value => value.As<IDictionary<string, object>>())
                    .Select(city => new TripCitySummaryDTO
                    {
                        Id = city["Id"].As<int>(),
                        Name = city["Name"].As<string>()
                    })
                    .ToList(),

                ActivityCount = record["ActivityCount"].As<int>(),
                ParticipantCount = record["ParticipantCount"].As<int>(),
                ReviewCount = record["ReviewCount"].As<int>(),
                AverageStars = record["AverageStars"].As<double>()
            };
        }

        private static TripDetailsDTO MapTripDetails(IRecord record)
        {
            return new TripDetailsDTO
            {
                Id = record["Id"].As<int>(),

                StartDate = record["StartDate"] is null
                    ? null
                    : record["StartDate"].As<LocalDateTime>().ToDateTime(),

                EndDate = record["EndDate"] is null
                    ? null
                    : record["EndDate"].As<LocalDateTime>().ToDateTime(),

                IsCompleted = record["IsCompleted"].As<bool>(),

                PlanNotes = record["PlanNotes"] is null
                    ? null
                    : record["PlanNotes"].As<string>(),

                ExperienceNotes = record["ExperienceNotes"] is null
                    ? null
                    : record["ExperienceNotes"].As<string>(),

                Cities = record["Cities"].As<List<object>>()
                    .Select(value => value.As<IDictionary<string, object>>())
                    .Select(city => new TripDestinationDTO
                    {
                        Id = city["Id"].As<int>(),
                        City = city["City"].As<string>(),
                        Country = city["Country"].As<string>(),
                        Continent = city["Continent"].As<string>()
                    })
                    .ToList()
            };
        }

        private static TripActivityDTO MapTripActivityDTO(IRecord record)
        {
            return new TripActivityDTO
            {
                Id = record["Id"].As<int>(),
                CityId = record["CityId"].As<int>(),
                Name = record["Name"].As<string>(),
                Description = record["Description"] is null
                    ? null
                    : record["Description"].As<string>()
            };
        }

        private static TripParticipantDTO MapTripParticipantDTO(IRecord record)
        {
            return new TripParticipantDTO
            {
                Id = record["Id"].As<int>(),
                FirstName = record["FirstName"].As<string>(),
                LastName = record["LastName"].As<string>()
            };
        }

        private static TripRelationsDTO MapTripRelations(IRecord record)
        {
            return new TripRelationsDTO
            {
                CityIds = record["CityIds"].As<List<object>>()
                    .Select(value => value.As<int>())
                    .ToList(),

                Activities = record["Activities"].As<List<object>>()
                    .Select(value => value.As<IDictionary<string, object>>())
                    .Select(activity => new TripActivityRelationDTO
                    {
                        Id = activity["Id"].As<int>(),
                        CityId = activity["CityId"].As<int>()
                    })
                    .ToList(),

                ParticipantIds = record["ParticipantIds"].As<List<object>>()
                    .Select(value => value.As<int>())
                    .ToList()
            };
        }

        #endregion
    }
}
