using MongoDB.Bson;
using MongoDB.Driver;

namespace OCR.Repositories
{
    public class VectorRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public VectorRepository(IConfiguration configuration)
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

        /// <summary>
        /// Returns the embedding vector of the stored document for similarity search.
        /// </summary>
        public async Task<float[]?> GetStoredEmbeddingAsync()
        {
            var doc = await _collection
                .Find(FilterDefinition<BsonDocument>.Empty)
                .FirstOrDefaultAsync();

            if (doc == null || !doc.Contains("embedding"))
                return null;

            return doc["embedding"].AsBsonArray
                .Select(v => (float)v.AsDouble)
                .ToArray();
        }

        /// <summary>
        /// Computes cosine similarity between two vectors.
        /// Returns a score between 0 (no match) and 1 (perfect match).
        /// </summary>
        public static float CosineSimilarity(float[] a, float[] b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("Vectors must be the same length.");

            float dot = 0, magA = 0, magB = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                magA += a[i] * a[i];
                magB += b[i] * b[i];
            }

            return (magA == 0 || magB == 0)
                ? 0f
                : dot / (MathF.Sqrt(magA) * MathF.Sqrt(magB));
        }
    }
}