using Neo4j.Driver;
using TravelApp.BusinessLogic.DTOs.Achievements;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.DataAccess.GraphRepositories.Transaction;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>
    /// Implements database operations for achievements using Neo4j.
    /// </summary>
    public class GraphAchievementRepository : IAchievementRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>
        /// Initializes a new instance of the GraphAchievementRepository class.
        /// </summary>
        /// <param name="transaction">The shared Neo4j transaction.</param>
        public GraphAchievementRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        /// <inheritdoc />
        public async Task<List<AchievementDto>> GetDefinitionsAsync()
        {
            const string query = """
                MATCH (achievement:Achievement)
                RETURN achievement.id AS Id,
                       achievement.Name AS Name,
                       achievement.Description AS Description
                ORDER BY achievement.Name
                """;

            List<IRecord> records = await _transaction.QueryAsync(query);

            List<AchievementDto> result = records.Select(record => new AchievementDto
                {
                    Id = record["Id"].As<int>(),
                    Name = record["Name"].As<string>(),
                    Description = record["Description"].As<string>()
                })
                .ToList();

            return result;
        }

        /// <inheritdoc />
        public async Task<List<EarnedAchievementDto>> GetEarnedByUserAsync(int userId)
        {
            const string query = """
                MATCH (user:User {id: $userId})
                      -[earned:Earned]->(achievement:Achievement)
                RETURN achievement.id AS AchievementId,
                       achievement.Name AS Name,
                       achievement.Description AS Description,
                       earned.EarnedAt AS EarnedAt
                ORDER BY earned.EarnedAt DESC
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { userId });

            List<EarnedAchievementDto> responseList = [];

            foreach (IRecord record in records)
            {
                EarnedAchievementDto response = new EarnedAchievementDto
                {
                    AchievementId = record["AchievementId"].As<int>(),
                    Name = record["Name"].As<string>(),
                    Description = record["Description"].As<string>(),
                    EarnedAt = DateTime.SpecifyKind(
                        record["EarnedAt"].As<ZonedDateTime>().UtcDateTime,
                        DateTimeKind.Unspecified)
                };
                responseList.Add(response);
            }
            return responseList;
        }
    }
}