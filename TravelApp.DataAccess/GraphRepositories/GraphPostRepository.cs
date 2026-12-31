using Neo4j.Driver;
using TravelApp.BusinessLogic.DTOs.Posts;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Posts;
using TravelApp.BusinessLogic.Models.Users;
using TravelApp.DataAccess.GraphRepositories.Transaction;

namespace TravelApp.DataAccess.GraphRepositories
{
    /// <summary>
    /// Implements database operations for posts using Neo4j.
    /// </summary>
    public class GraphPostRepository : IPostRepository
    {
        private readonly GraphTransaction _transaction;

        /// <summary>
        /// Initializes a new instance of the GraphPostRepository class.
        /// </summary>
        /// <param name="transaction">The shared Neo4j transaction.</param>
        public GraphPostRepository(GraphTransaction transaction)
        {
            _transaction = transaction;
        }

        /// <inheritdoc />
        public async Task<Post?> GetPostByIdAsync(int postId)
        {
            const string query = """
            MATCH (post:Post {id: $postId})-[:Wrote]->(user:User)

            RETURN post.id AS Id,
                   post.Content AS Content,
                   user.id AS UserId,
                   user.FirstName AS FirstName,
                   user.LastName AS LastName,
                   user.Birthday AS Birthday,
                   user.IsPrivate AS IsPrivate,
                   user.CreatedAt AS CreatedAt
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { postId });

            IRecord? record = records.SingleOrDefault();

            return record is null
                ? null
                : MapPost(record);
        }

        /// <inheritdoc />
        public async Task<List<Post>> GetPostsByUserIdAsync(int userId)
        {
            const string query = """
            MATCH (post:Post)-[:Wrote]->(user:User {id: $userId})

            RETURN post.id AS Id,
                   post.Content AS Content,
                   user.id AS UserId,
                   user.FirstName AS FirstName,
                   user.LastName AS LastName,
                   user.Birthday AS Birthday,
                   user.IsPrivate AS IsPrivate,
                   user.CreatedAt AS CreatedAt
            """;

            List<IRecord> records = await _transaction.QueryAsync(query, new { userId });

            return records.Select(MapPost).ToList();
        }

        /// <inheritdoc />
        public async Task<Post> AddPostAsync(Post post)
        {
            if (post.User is null)
            {
                throw new InvalidOperationException("A user is required when creating a post.");
            }

            const string query = """
            MATCH (user:User {id: $userId})
            MATCH (sequence:IdSequence {name: 'Post'})

            SET sequence.value = sequence.value + 1

            CREATE (post:Post {
                id: sequence.value,
                Id: sequence.value,
                Content: $content,
                User_Id: $userId
            })

            CREATE (post)-[:Wrote]->(user)

            RETURN post.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(query,
                new 
                {
                    userId = post.User.Id,
                    content = post.Content
                });

            if (records.Count != 1)
            {
                throw new InvalidOperationException("Post creation failed. Check the user and Id sequence.");
            }

            post.Id = records.Single()["Id"].As<int>();

            return post;
        }

        /// <inheritdoc />
        public async Task UpdatePostAsync(UpdatePostDTO post)
        {
            const string query = """
            MATCH (post:Post {id: $postId})

            SET post.Content = coalesce($content, post.Content)

            RETURN post.id AS Id
            """;

            List<IRecord> records = await _transaction.QueryAsync(query,
                new
                {
                    postId = post.Id,
                    content = post.Content
                });

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException($"Post {post.Id} was not found.");
            }
        }

        /// <inheritdoc />
        public async Task DeletePostAsync(int postId)
        {
            const string query = """
            MATCH (post:Post {id: $postId})

            WITH post, post.id AS Id

            DETACH DELETE post

            RETURN Id
            """;

            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "postId", postId }
            };

            List<IRecord> records = await _transaction.QueryAsync(query, parameters);

            if (records.Count == 0)
            {
                throw new TravelAppNotFoundException($"Post {postId} was not found.");
            }
        }

        private static Post MapPost(IRecord record)
        {
            LocalDate birthday = record["Birthday"].As<LocalDate>();

            return new Post
            {
                Id = record["Id"].As<int>(),
                Content = record["Content"].As<string>(),

                User = new TravelUser
                {
                    Id = record["UserId"].As<int>(),
                    FirstName = record["FirstName"].As<string>(),
                    LastName = record["LastName"].As<string>(),
                    Birthday = new DateOnly(
                        birthday.Year, birthday.Month, birthday.Day),
                    IsPrivate = record["IsPrivate"].As<bool>(),
                    CreatedAt = record["CreatedAt"]
                        .As<LocalDateTime>().ToDateTime()
                }
            };
        }
    }
}
