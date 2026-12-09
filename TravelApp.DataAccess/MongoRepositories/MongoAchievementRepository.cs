using MongoDB.Bson;
using MongoDB.Driver;
using TravelApp.BusinessLogic.DTOs.Achievements;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Achievements;

namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Implements database operations for achievements using MongoDB.</summary>
    public class MongoAchievementRepository : IAchievementRepository
    {
        private readonly IMongoCollection<Achievement> _achievements;
        private readonly IMongoCollection<BsonDocument> _users;
        private readonly IClientSessionHandle _session;

        /// <summary>Initializes a new instance of the MongoAchievementRepository class. </summary>
        public MongoAchievementRepository(IMongoDatabase database, IClientSessionHandle session)
        {
            _achievements = database.GetCollection<Achievement>("achievements");

            _users = database.GetCollection<BsonDocument>("users");

            _session = session;
        }

        /// <inheritdoc />
        public async Task<List<AchievementDto>> GetDefinitionsAsync()
        {
            List<Achievement> achievements = await _achievements
                .Find(_session, achievement => true)
                .SortBy(achievement => achievement.Name)
                .ToListAsync();

            List<AchievementDto> result = achievements.Select(achievement => new AchievementDto
            {
                Id = achievement.Id,
                Name = achievement.Name,
                Description = achievement.Description
            }).ToList();

            return result;
        }

        /// <inheritdoc />
        public async Task<List<EarnedAchievementDto>> GetEarnedByUserAsync(int userId)
        {
            BsonDocument? user = await _users
                .Find(_session, Builders<BsonDocument>.Filter.Eq("_id", userId.ToString()))
                .Project(Builders<BsonDocument>.Projection.Include("earnedAchievements"))
                .FirstOrDefaultAsync();

            List<EarnedAchievementDto> responseList = [];

            if (user is null ||
                !user.TryGetValue("earnedAchievements", out BsonValue earnedAchievements) ||
                earnedAchievements.IsBsonNull)
            {
                return responseList;
            }

            foreach (BsonValue value in user["earnedAchievements"].AsBsonArray)
            {
                BsonDocument earnedAchiev = value.AsBsonDocument;

                EarnedAchievementDto response = new EarnedAchievementDto
                {
                    AchievementId = int.Parse(earnedAchiev["achievementId"].AsString),
                    Name = earnedAchiev["name"].AsString,
                    Description = earnedAchiev["description"].AsString,
                    EarnedAt = earnedAchiev["earnedAt"].AsBsonDateTime.ToUniversalTime()
                };

                responseList.Add(response);
            }

            return responseList
                .OrderByDescending(achievement => achievement.EarnedAt)
                .ToList();
        }
    }
}