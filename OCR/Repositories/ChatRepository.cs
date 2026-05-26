using MongoDB.Bson;
using MongoDB.Driver;
using OCR.Models;

namespace OCR.Repositories
{
    public class ChatRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public ChatRepository(IConfiguration configuration)
        {
            var connectionString = configuration["MongoDb:ConnectionString"]
                ?? throw new ArgumentNullException("MongoDb:ConnectionString");
            var databaseName = configuration["MongoDb:DatabaseName"]
                ?? throw new ArgumentNullException("MongoDb:DatabaseName");

            // Uses separate collection for chat history
            var collectionName = configuration["MongoDb:ChatCollectionName"]
                ?? "chat_history";

            var client = new MongoClient(connectionString);
            var database = client.GetDatabase(databaseName);

            _collection = database.GetCollection<BsonDocument>(collectionName);

            // Ensure index on conversation_id for fast lookups
            var indexModel = new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("conversation_id"));
            _collection.Indexes.CreateOne(indexModel);
        }

        /// <summary>
        /// Saves a user or assistant message to MongoDB chat_history collection.
        /// </summary>
        public async Task SaveMessageAsync(
            string conversationId,
            string role,
            string content,
            float[]? embedding = null)
        {
            var document = new BsonDocument
            {
                { "conversation_id", conversationId },
                { "role",            role },
                { "content",         content }
            };

            // Store embedding only for user messages
            if (embedding != null && embedding.Length > 0)
            {
                var embeddingBson = new BsonArray(
                    embedding.Select(f => (BsonValue)(double)f));
                document.Add("embedding", embeddingBson);
            }

            await _collection.InsertOneAsync(document);
        }

        /// <summary>
        /// Returns full conversation history ordered oldest to newest.
        /// </summary>
        public async Task<List<ConversationMessage>> GetHistoryAsync(string conversationId)
        {
            var filter = Builders<BsonDocument>.Filter
                .Eq("conversation_id", conversationId);

            var sort = Builders<BsonDocument>.Sort
                .Ascending("created_at");

            var docs = await _collection
                .Find(filter)
                .Sort(sort)
                .ToListAsync();

            return docs.Select(d => new ConversationMessage
            {
                Role = d["role"].AsString,
                Content = d["content"].AsString,
                Timestamp = d["created_at"].ToUniversalTime()
            }).ToList();
        }

        /// <summary>
        /// Clears all messages for a conversation (reset).
        /// </summary>
        public async Task ClearConversationAsync(string conversationId)
        {
            var filter = Builders<BsonDocument>.Filter
                .Eq("conversation_id", conversationId);
            await _collection.DeleteManyAsync(filter);
        }
    }
}