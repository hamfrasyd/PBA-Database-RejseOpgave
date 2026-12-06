using MongoDB.Bson;
using TravelDb.Migrator.Models;
using static TravelDb.Migrator.Mapper.MongoMapper.SqlMapping;

namespace TravelDb.Migrator.Mapper.MongoMapper;

/// <summary>Turns SQL trips into MongoDB documents.</summary>
public static class TripMapper
{
    /// <summary>Creates one document for each trip, including its stops, people, and activities.</summary>
    /// <param name="snapshot">The copied SQL data.</param>
    /// <returns>The trip documents.</returns>
    // Opretter alle rejser som dokumenter til MongoDB.
    public static List<BsonDocument> Map(SqlSnapshot snapshot)
    {
        var documents = new List<BsonDocument>();

        // Henter rejser og tilhørende oplysninger fra SQL.
        var trips = Rows(snapshot, "Trip");
        var stops = Rows(snapshot, "TripStop");
        var participants = Rows(snapshot, "TripParticipant");
        var groupTrips = Rows(snapshot, "GroupTrip");
        var tripActivities = Rows(snapshot, "TripActivity");
        var reviews = Rows(snapshot, "Review");

        // Gennemgår hver rejse fra SQL.
        foreach (var trip in trips)
        {
            string tripId = Id(trip);

            // Finder rejsens destinationer og tilføjer byoplysninger.
            var destinations = stops
                .Where(s => Id(s, "Trip_Id") == tripId)
                .OrderBy(s => Convert.ToInt32(s["Position"]))
                .Select(s => new BsonDocument
                {
                    ["city"] = CityMapper.MapEmbedded(snapshot, Id(s, "City_Id")),
                    ["position"] = Value(s, "Position")
                });

            // Finder de brugere, der deltager i rejsen.
            var users = participants
                .Where(p => Id(p, "Trip_Id") == tripId)
                .Select(p => new BsonDocument
                {
                    ["userId"] = Id(p, "User_Id"),
                    ["role"] = Value(p, "Role")
                });

            // Finder de grupper, der er tilknyttet rejsen.
            var groups = groupTrips
                .Where(g => Id(g, "Trip_Id") == tripId)
                .Select(g => new BsonDocument
                {
                    ["groupId"] = Id(g, "Group_Id")
                });

            // Finder rejsens aktiviteter og opretter indlejrede dokumenter.
            var activities = tripActivities
                .Where(a => Id(a, "Trip_Id") == tripId)
                .Select(a => ActivityMapper.MapEmbedded(snapshot, Id(a, "Activity_Id")));

            // Finder rejsens anmeldelser med oplysninger om brugeren.
            var tripReviews = reviews
                .Where(r => Id(r, "Trip_Id") == tripId)
                .Select(r => new BsonDocument
                {
                    ["reviewId"] = Id(r),
                    ["rating"] = Value(r, "Stars"),
                    ["content"] = Value(r, "Content"),
                    ["createdAt"] = Value(r, "CreatedAt"),
                    ["updatedAt"] = Value(r, "UpdatedAt"),
                    ["user"] = UserMapper.MapReference(snapshot, Id(r, "User_Id"))
                });

            // Samler alle oplysninger i ét MongoDB-dokument.
            var document = new BsonDocument
            {
                ["_id"] = tripId,
                ["startDate"] = Value(trip, "StartDate"),
                ["endDate"] = Value(trip, "EndDate"),
                ["status"] = Value(trip, "Status"),
                ["title"] = Value(trip, "Title"),
                ["isPrivate"] = Value(trip, "IsPrivate"),
                ["experienceNotes"] = Value(trip, "ExperienceNotes"),
                ["planNotes"] = Value(trip, "PlanNotes"),
                ["destinations"] = Array(destinations),
                ["participants"] = Array(users),
                ["groupParticipants"] = Array(groups),
                ["reviews"] = Array(tripReviews),
                ["activities"] = Array(activities)
            };
            documents.Add(document);
        }
        return documents;
    }
}
