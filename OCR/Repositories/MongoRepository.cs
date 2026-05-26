using MongoDB.Bson;
using MongoDB.Driver;

namespace OCR.Repositories
{
    public class MongoRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoRepository(IConfiguration configuration)
        {
            var connectionString = configuration["MongoDb:ConnectionString"]
                ?? throw new ArgumentNullException("MongoDb:ConnectionString");
            var databaseName = configuration["MongoDb:DatabaseName"]
                ?? throw new ArgumentNullException("MongoDb:DatabaseName");
            var collectionName = configuration["MongoDb:CollectionName"]
                ?? throw new ArgumentNullException("MongoDb:CollectionName");

            var client = new MongoClient(connectionString);
            _collection = client
                .GetDatabase(databaseName)
                .GetCollection<BsonDocument>(collectionName);
        }

        // ── UPLOAD API ─────────────────────────────────────
        public async Task DeleteAllAsync()
        {
            var filter = Builders<BsonDocument>.Filter.Or(
                Builders<BsonDocument>.Filter.Eq("type", "chunk"),
                Builders<BsonDocument>.Filter.Eq("type", "extracted_json")
            );
            await _collection.DeleteManyAsync(filter);
        }

        public async Task SaveChunkAsync(int chunkIndex, string chunkText, float[] embedding)
        {
            var embeddingBson = new BsonArray(embedding.Select(f => (BsonValue)(double)f));
            var document = new BsonDocument
            {
                { "type",        "chunk" },
                { "chunk_index", chunkIndex },
                { "chunk_text",  chunkText },
                { "embedding",   embeddingBson },
                { "created_at",  DateTime.UtcNow }
            };
            await _collection.InsertOneAsync(document);
        }

        public async Task SaveExtractedJsonAsync(string extractedJson)
        {
            var document = new BsonDocument
            {
                { "type",           "extracted_json" },
                { "extracted_json", extractedJson },
                { "created_at",     DateTime.UtcNow }
            };
            await _collection.InsertOneAsync(document);
        }

        public async Task<List<BsonDocument>> GetAllChunksAsync()
        {
            var filter = Builders<BsonDocument>.Filter.Eq("type", "chunk");
            return await _collection.Find(filter).ToListAsync();
        }

        public async Task<string?> GetExtractedJsonAsync()
        {
            var filter = Builders<BsonDocument>.Filter.Eq("type", "extracted_json");
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc?.Contains("extracted_json") == true
                ? doc["extracted_json"].AsString
                : null;
        }

        // ── ASK API ────────────────────────────────────────
        public async Task DeleteJsonChunksAsync()
        {
            var filter = Builders<BsonDocument>.Filter.Eq("type", "json_chunk");
            await _collection.DeleteManyAsync(filter);
        }

        public async Task SaveJsonChunkAsync(int chunkIndex, string chunkText, float[] embedding)
        {
            var embeddingBson = new BsonArray(embedding.Select(f => (BsonValue)(double)f));
            var document = new BsonDocument
            {
                { "type",        "json_chunk" },
                { "chunk_index", chunkIndex },
                { "chunk_text",  chunkText },
                { "embedding",   embeddingBson },
                { "created_at",  DateTime.UtcNow }
            };
            await _collection.InsertOneAsync(document);
        }

        public async Task<List<BsonDocument>> GetAllJsonChunksAsync()
        {
            var filter = Builders<BsonDocument>.Filter.Eq("type", "json_chunk");
            return await _collection.Find(filter).ToListAsync();
        }
    }
}