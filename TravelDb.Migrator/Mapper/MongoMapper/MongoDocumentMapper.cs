using static TravelDb.Migrator.Mapper.MongoMapper.SqlMapping;
using MongoDB.Bson;
using TravelDb.Migrator.Models;

namespace TravelDb.Migrator.Mapper.MongoMapper;

/// <summary>Builds all MongoDB collections from the copied SQL data.</summary>
public class MongoDocumentMapper
{
    /// <summary>Turns the SQL data into documents for each MongoDB collection.</summary>
    /// <param name="snapshot">The copied SQL data.</param>
    /// <returns>The documents grouped by collection name.</returns>
    // Samler dokumenter fra alle seks mappers til MongoDB.
    public Dictionary<string, List<BsonDocument>> Map(SqlSnapshot snapshot)
    {
        Dictionary<string, List<BsonDocument>> collections = new Dictionary<string, List<BsonDocument>>
        {
            ["trips"] = TripMapper.Map(snapshot),
            ["users"] = UserMapper.Map(snapshot),
            ["cities"] = CityMapper.Map(snapshot),
            ["activities"] = ActivityMapper.Map(snapshot),
            ["groups"] = GroupMapper.Map(snapshot),
            ["achievements"] = AchievementMapper.Map(snapshot),
            ["socialRequests"] = Rows(snapshot, "SocialRequest").Select(row => new BsonDocument
            {
                ["_id"] = Id(row), ["senderId"] = Id(row, "SenderId"), ["receiverId"] = Id(row, "ReceiverId"),
                ["groupId"] = row["GroupId"] is null ? BsonNull.Value : new BsonString(Id(row, "GroupId")),
                ["status"] = Value(row, "Status"), ["createdAt"] = Value(row, "CreatedAt"), ["respondedAt"] = Value(row, "RespondedAt")
            }).ToList(),
            ["accounts"] = Rows(snapshot, "UserAccount").Select(row => new BsonDocument
            {
                ["_id"] = Id(row, "TravelUserId"), ["userName"] = Value(row, "UserName"), ["normalizedUserName"] = Value(row, "NormalizedUserName"),
                ["passwordHash"] = Value(row, "PasswordHash"), ["role"] = Value(row, "Role"), ["isActive"] = Value(row, "IsActive")
            }).ToList()
        };

        return collections;
    }
}
