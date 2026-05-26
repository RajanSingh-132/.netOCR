using OCR.Repositories;

namespace OCR.Services
{
    public class RetrievalService
    {
        private readonly MongoRepository _mongoRepository;
        private readonly VectorRepository _vectorRepository;
        private readonly BedrockService _bedrockService;

        public RetrievalService(
            MongoRepository mongoRepository,
            VectorRepository vectorRepository,
            BedrockService bedrockService)
        {
            _mongoRepository = mongoRepository;
            _vectorRepository = vectorRepository;
            _bedrockService = bedrockService;
        }

        /// <summary>
        /// Returns the extracted JSON from the latest uploaded file.
        /// </summary>
        public async Task<string?> GetExtractedJsonAsync()
        {
            return await _mongoRepository.GetExtractedJsonAsync();
        }

        /// <summary>
        /// Computes similarity between a query and all stored chunks.
        /// Returns the best matching chunk text.
        /// </summary>
        public async Task<string?> GetBestMatchingChunkAsync(string query)
        {
            // Get all stored chunks
            var chunks = await _mongoRepository.GetAllChunksAsync();
            if (chunks == null || chunks.Count == 0)
                return null;

            // Generate embedding for the query
            var queryEmbedding = await _bedrockService.GenerateEmbeddingAsync(query);

            string? bestChunk = null;
            float bestScore = -1f;

            foreach (var chunk in chunks)
            {
                if (!chunk.Contains("embedding") || !chunk.Contains("chunk_text"))
                    continue;

                // Get stored embedding
                var storedEmbedding = chunk["embedding"].AsBsonArray
                    .Select(v => (float)v.AsDouble)
                    .ToArray();

                // Compute similarity
                var score = VectorRepository.CosineSimilarity(queryEmbedding, storedEmbedding);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestChunk = chunk["chunk_text"].AsString;
                }
            }

            return bestChunk;
        }
    }
}