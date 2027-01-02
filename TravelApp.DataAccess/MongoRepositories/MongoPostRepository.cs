using MongoDB.Bson;
using MongoDB.Driver;
using TravelApp.BusinessLogic.DTOs.Posts;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Posts;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.DataAccess.MongoRepositories
{
    /// <summary>Implements database operations for posts using MongoDB.</summary>
    public class MongoPostRepository : IPostRepository
    {
        private readonly IMongoCollection<BsonDocument> _users;
        private readonly IClientSessionHandle _session;
        private readonly MongoIdGenerator _idGenerator;

        /// <summary>Initializes a new instance of the MongoPostRepository class.</summary>
        public MongoPostRepository(IMongoDatabase database, IClientSessionHandle session, MongoIdGenerator idGenerator)
        {
            _users = database.GetCollection<BsonDocument>("users");
            _session = session;
            _idGenerator = idGenerator;
        }

        /// <inheritdoc />
        public async Task<Post?> GetPostByIdAsync(int postId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("posts._id", postId.ToString());

            BsonDocument? user = await _users
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            if (user is null)
            {
                return null;
            }

            BsonDocument post = user["posts"].AsBsonArray
                .Select(value => value.AsBsonDocument)
                .First(item => item["_id"].AsString == postId.ToString());

            return MapPost(post, user);
        }

        /// <inheritdoc />
        public async Task<List<Post>> GetPostsByUserIdAsync(int userId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", userId.ToString());

            BsonDocument? user = await _users
                .Find(_session, filter)
                .FirstOrDefaultAsync();

            if (user is null)
            {
                return new List<Post>();
            }

            List<Post> posts = user["posts"].AsBsonArray
                .Select(value => value.AsBsonDocument)
                .Select(post => MapPost(post, user))
                .ToList();

            return posts;
        }

        /// <inheritdoc />
        public async Task<Post> AddPostAsync(Post post)
        {
            if (post.User is null)
            {
                throw new InvalidOperationException("A user is required when creating a post.");
            }

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", post.User.Id.ToString());

            bool userExists = await _users
                .Find(_session, filter)
                .AnyAsync();

            if (!userExists)
            {
                throw new InvalidOperationException("The user must exist before a post can be added.");
            }

            post.Id = await _idGenerator.GetNextIdAsync("posts");

            BsonDocument document = new BsonDocument
            {
                { "_id", post.Id.ToString() },
                { "content", post.Content }
            };

            UpdateDefinition<BsonDocument> update = Builders<BsonDocument>.Update.Push("posts", document);

            await _users.UpdateOneAsync(_session, filter, update);

            return post;
        }

        /// <inheritdoc />
        public async Task UpdatePostAsync(UpdatePostDTO post)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("posts._id", post.Id.ToString());

            bool postExists = await _users
                .Find(_session, filter)
                .AnyAsync();

            if (!postExists)
            {
                throw new TravelAppNotFoundException($"Post {post.Id} was not found.");
            }

            if (post.Content is not null)
            {
                UpdateDefinition<BsonDocument> update = Builders<BsonDocument>.Update.Set("posts.$.content", post.Content);

                await _users.UpdateOneAsync(_session, filter, update);
            }
        }

        /// <inheritdoc />
        public async Task DeletePostAsync(int postId)
        {
            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("posts._id", postId.ToString());

            UpdateDefinition<BsonDocument> update =
                Builders<BsonDocument>.Update.PullFilter("posts",
                    Builders<BsonDocument>.Filter.Eq("_id", postId.ToString()));

            UpdateResult result = await _users.UpdateOneAsync(_session, filter, update);

            if (result.MatchedCount == 0)
            {
                throw new TravelAppNotFoundException($"Post {postId} was not found.");
            }
        }

        private static Post MapPost(BsonDocument post, BsonDocument user)
        {
            return new Post
            {
                Id = int.Parse(post["_id"].AsString),
                Content = post["content"].AsString,

                User = new TravelUser
                {
                    Id = int.Parse(user["_id"].AsString),
                    FirstName = user["firstName"].AsString,
                    LastName = user["lastName"].AsString,
                    Birthday = DateOnly.FromDateTime(
                        user["birthday"].AsBsonDateTime.ToUniversalTime()),
                    IsPrivate = user["isPrivate"].AsBoolean,
                    CreatedAt = user["createdAt"].AsBsonDateTime.ToUniversalTime()
                }
            };
        }
    }
}
