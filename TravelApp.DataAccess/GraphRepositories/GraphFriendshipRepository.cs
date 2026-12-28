using TravelApp.DataAccess.GraphRepositories.Transaction;
using TravelApp.BusinessLogic.Models.Friendships;
using TravelApp.BusinessLogic.Models.Users;
using TravelApp.BusinessLogic.DTOs.Friendships;
using TravelApp.BusinessLogic.Interfaces;
using Neo4j.Driver;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>Implements database operations for friendships using Neo4j.</summary>
    public class GraphFriendshipRepository : IFriendshipRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>Initializes a new instance of the GraphFriendshipRepository class.</summary>
        public GraphFriendshipRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        /// <summary>Checks whether two users are already friends.</summary>
        public async Task<bool> FriendshipExistsAsync(int firstUserId, int secondUserId)
        {
            const string query = """
                RETURN EXISTS {MATCH (:User {id: $firstUserId})-[:Friend_With]-(:User {id: $secondUserId})} AS FriendshipExists   
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { firstUserId, secondUserId });

            return records.Single()["FriendshipExists"].As<bool>();
        }

        /// <summary>Retrieves a friendship by its identifier.</summary>
        public async Task<Friendship?> GetByIdAsync(int friendshipId)
        {
            const string query = """
                MATCH (firstUser:User)-[friendship:Friend_With {Id: $friendshipId}]->(secondUser:User)

                RETURN friendship.Id AS Id,
                    friendship.StartDate AS StartDate,
                    firstUser.id AS FirstUserId,
                    firstUser.FirstName AS FirstUserFirstName,
                    firstUser.LastName AS FirstUserLastName,
                    secondUser.id AS SecondUserId,
                    secondUser.FirstName AS SecondUserFirstName,
                    secondUser.LastName AS SecondUserLastName
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { friendshipId });

            IRecord? record = records.SingleOrDefault();

            if (record is null)
            {
                return null;
            }

            return new Friendship
            {
                Id = record["Id"].As<int>(), 
                StartDate = record["StartDate"].As<LocalDateTime>().ToDateTime(),

                UserA = new TravelUser
                {
                    Id = record["FirstUserId"].As<int>(),
                    FirstName = record["FirstUserFirstName"].As<string>(),
                    LastName = record["FirstUserLastName"].As<string>()
                },

                UserB = new TravelUser
                {
                    Id = record["SecondUserId"].As<int>(),
                    FirstName = record["SecondUserFirstName"].As<string>(),
                    LastName = record["SecondUserLastName"].As<string>()
                }
            };
        }

        /// <summary>Retrieves the friends of a user.</summary>
        public async Task<List<FriendDTO>> GetFriendsAsync(int userId, int viewerId, bool canSeePrivateFriends)
        {
            const string query = """
                MATCH (user:User {id: $userId})-[friendship:Friend_With]-(friend:User)

                WHERE $canSeePrivateFriends OR friend.IsPrivate = false OR friend.id = $viewerId

                RETURN friendship.Id AS FriendshipId,
                    friend.id AS UserId,
                    friend.FirstName AS FirstName,
                    friend.LastName AS LastName,
                    friendship.StartDate AS StartDate

                ORDER BY FirstName, LastName, UserId
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new
                {
                    userId,
                    viewerId,
                    canSeePrivateFriends
                });

            List<FriendDTO> result = records.Select(record => new FriendDTO
                {
                    FriendshipId = record["FriendshipId"].As<int>(),
                    UserId = record["UserId"].As<int>(),
                    FirstName = record["FirstName"].As<string>(),
                    LastName = record["LastName"].As<string>(),
                    StartDate = record["StartDate"].As<LocalDateTime>().ToDateTime()
                }).ToList();

            return result;
        }

        /// <summary>Adds a friendship between two users.</summary>
        public async Task AddAsync(Friendship friendship, int firstUserId, int secondUserId)
        {
            const string query = """
                MATCH (firstUser:User {id: $firstUserId})
                MATCH (secondUser:User {id: $secondUserId})
                MATCH (sequence:IdSequence {name: 'Friendship'})

                SET sequence.value = sequence.value + 1

                CREATE (firstUser)-[friendship:Friend_With {Id: sequence.value, StartDate: $startDate}]->(secondUser)

                RETURN friendship.Id AS Id
                """;

            List<IRecord> records = await _transaction.QueryAsync(query, new
                {
                    firstUserId,
                    secondUserId,
                    startDate = new LocalDateTime(friendship.StartDate)
                });

            if (records.Count != 1)
            {
                throw new InvalidOperationException("Friendship creation failed. Check the users and ID sequence.");
            }

            friendship.Id = records[0]["Id"].As<int>();
        }

        /// <summary>Deletes a friendship between two users.</summary>
        public async Task DeleteAsync(Friendship friendshipFromDb)
        {
            const string query = """
                MATCH (:User)-[friendship:Friend_With {Id: $friendshipId}]->(:User)

                DELETE friendship
                """;

            await _transaction.QueryAsync(query, new { friendshipId = friendshipFromDb.Id });
        }
    }
}