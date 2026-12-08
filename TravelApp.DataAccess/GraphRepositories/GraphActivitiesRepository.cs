using Neo4j.Driver;
using System;
using System.Collections.Generic;
using System.Text;
using TravelApp.BusinessLogic.DTOs.Activities;
using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Activities;
using TravelApp.DataAccess.GraphRepositories.Transaction;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>
    /// Implements database operations for activities using Neo4j.
    /// </summary>
    public class GraphActivitiesRepository : IActivitiesRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>
        /// Initializes a new instance of the
        /// GraphActivitiesRepository class.
        /// </summary>
        /// <param name="transaction">
        /// The shared Neo4j transaction.
        /// </param>
        public GraphActivitiesRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        #region Create - Activities
        /// <inheritdoc />
        public async Task CreateActivityAsync(Activity activity, int cityId)
        {
            const string query = """
                MATCH (city:City {id: $cityId})
                MATCH (sequence:IdSequence {name: 'Activity'})

                SET sequence.value = sequence.value + 1

                CREATE (activity:Activity {
                    id: sequence.value,
                    Name: $name,
                    Description: $description
                })

                CREATE (activity)-[:Takes_Place_In]->(city)

                RETURN activity.id AS Id
                """;

            List<IRecord> records = await _transaction.QueryAsync(query,
                new
                {
                    cityId,
                    name = activity.Name,
                    description = activity.Description
                });

            if (records.Count != 1)
            {
                throw new InvalidOperationException("Activity creation failed. Check the city and ID sequence.");
            }
            activity.Id = records[0]["Id"].As<int>();
        }
        #endregion

        #region Delete - Activities

        /// <inheritdoc />
        public async Task DeleteAsync(int activityId)
        {
            const string checkQuery = """
                MATCH (activity:Activity {id: $activityId})

                RETURN EXISTS {
                    MATCH (:Trip)-[:Includes_Activity]->(activity)
                } AS IsInTrip
                """;

            List<IRecord> records =
                await _transaction.QueryAsync(
                    checkQuery, new { activityId });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException(
                    $"Activity with ID {activityId} was not found.");
            }

            if (records.Single()["IsInTrip"].As<bool>())
            {
                throw new TravelAppConflictException(
                    "The activity cannot be deleted because it is part of a trip.");
            }

            const string deleteQuery = """
                MATCH (activity:Activity {id: $activityId})

                OPTIONAL MATCH
                    (activity)-[location:Takes_Place_In]->(:City)

                DELETE location

                WITH DISTINCT activity

                DELETE activity
                """;

            await _transaction.QueryAsync(
                deleteQuery, new { activityId });
        }
        #endregion

        #region Read - All Activities
        /// <inheritdoc />
        public async Task<PagedResultDTO<ActivityDTO>> GetActivitiesAsync(int? cityId, int pageNumber, int pageSize)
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

            const string countQuery = """
                MATCH (activity:Activity)
                      -[:Takes_Place_In]->(city:City)
                WHERE $cityId IS NULL OR city.id = $cityId
                RETURN count(activity) AS TotalCount
                """;

            List<IRecord> countRecords = await _transaction.QueryAsync(countQuery, new { cityId });

            int totalCount = countRecords.Single()["TotalCount"].As<int>();

            const string query = """
                MATCH (activity:Activity)
                      -[:Takes_Place_In]->(city:City)
                WHERE $cityId IS NULL OR city.id = $cityId

                RETURN activity.id AS Id,
                       city.id AS CityId,
                       activity.Name AS Name,
                       activity.Description AS Description

                ORDER BY activity.Name DESC, activity.id DESC
                SKIP $skip
                LIMIT $pageSize
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, 
                new
                {
                    cityId,
                    skip,
                    pageSize
                });

            List<ActivityDTO> items = records
                .Select(MapActivity)
                .ToList();

            return new PagedResultDTO<ActivityDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        #endregion

        #region Read - Activity by Id
        /// <inheritdoc />
        public async Task<ActivityDTO?> GetActivityByIdAsync(
            int activityId)
        {
            const string query = """
                MATCH (activity:Activity {id: $activityId})
                      -[:Takes_Place_In]->(city:City)

                RETURN activity.id AS Id,
                       city.id AS CityId,
                       activity.Name AS Name,
                       activity.Description AS Description
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { activityId });

            IRecord? record = records.SingleOrDefault();

            return record is null
                ? null
                : MapActivity(record);
        }
        #endregion

        #region Update - Activities
        /// <inheritdoc />
        public async Task<bool> UpdateActivityAsync(UpdateActivityDTO activityToUpdate)
        {
            const string query = """
                MATCH (activity:Activity {id: $activityId})
                MATCH (city:City {id: $cityId})

                SET activity.Name =
                    coalesce($name, activity.Name),

                    activity.Description =
                    coalesce($description, activity.Description)

                WITH activity, city

                OPTIONAL MATCH
                    (activity)-[oldLocation:Takes_Place_In]->(:City)

                DELETE oldLocation

                WITH DISTINCT activity, city

                MERGE (activity)-[:Takes_Place_In]->(city)

                RETURN activity.id AS Id
                """;

            List<IRecord> records = await _transaction.QueryAsync(
                query,
                new
                {
                    activityId = activityToUpdate.Id,
                    cityId = activityToUpdate.CityId,
                    name = activityToUpdate.Name,
                    description = activityToUpdate.Description
                });

            return records.Count > 0;
        }
        #endregion
    
        /// <summary>
        /// Maps a Neo4j record to an activity DTO.
        /// </summary>
        private static ActivityDTO MapActivity(IRecord record)
        {
            return new ActivityDTO
            {
                Id = record["Id"].As<int>(),
                CityId = record["CityId"].As<int>(),
                Name = record["Name"].As<string>(),
                Description = record["Description"] is null
                    ? null
                    : record["Description"].As<string>()
            };
        }
    }
}