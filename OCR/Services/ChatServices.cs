using OCR.Helpers;
using OCR.Models;
using OCR.Prompts;
using OCR.Repositories;
using OCR.Services;
using System.Text.Json;

namespace OCR.Services
{
    public class ChatService
    {
        private readonly LlmService _llmService;
        private readonly BedrockService _bedrockService;
        private readonly MongoRepository _mongoRepository;
        private readonly TextChunkHelper _textChunkHelper;
        private readonly IConfiguration _configuration;

        public ChatService(
            LlmService llmService,
            BedrockService bedrockService,
            MongoRepository mongoRepository,
            TextChunkHelper textChunkHelper,
            IConfiguration configuration)
        {
            _llmService = llmService;
            _bedrockService = bedrockService;
            _mongoRepository = mongoRepository;
            _textChunkHelper = textChunkHelper;
            _configuration = configuration;
        }

        /// <summary>
        /// Full Ask RAG pipeline:
        /// 1. Check if JSON chunks already exist in DB
        ///    - NO  → load JSON file → chunk → embed → store in DB
        ///    - YES → skip (already stored)
        /// 2. Retrieve all JSON chunks from DB as context
        /// 3. Build prompt with context + question
        /// 4. Ask Groq → get answer
        /// 5. Return answer (no conversation stored in DB)
        /// </summary>
        public async Task<ChatResponse> AskAsync(ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                throw new ArgumentException("Question cannot be empty.");

            if (string.IsNullOrWhiteSpace(request.ConversationId))
                throw new ArgumentException("ConversationId cannot be empty.");

            // ── Step 1: Check if JSON chunks exist in DB ──────────
            var existingChunks = await _mongoRepository.GetAllJsonChunksAsync();

            if (existingChunks.Count == 0)
            {
                // First time — load JSON file → chunk → embed → store
                await LoadJsonToDbAsync();

                // Reload chunks after storing
                existingChunks = await _mongoRepository.GetAllJsonChunksAsync();
            }
            // else — chunks already in DB, reuse directly ✅

            // ── Step 2: Build context from stored chunks ──────────
            var context = string.Join(" ", existingChunks
                .OrderBy(d => d["chunk_index"].AsInt32)
                .Select(d => d["chunk_text"].AsString));

            // ── Step 3: Build prompt ───────────────────────────────
            var prompt = ChatPrompt.OrderBotConversationPrompt(
                context,
                request.Question,
                new List<ConversationMessage>());

            // ── Step 4: Ask Groq ───────────────────────────────────
            var answer = await _llmService.AskGroqPlainAsync(prompt);

            // ── Step 5: Return response (nothing saved to DB) ──────
            return new ChatResponse
            {
                ConversationId = request.ConversationId,
                Question = request.Question,
                Answer = answer,
                Timestamp = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Loads JSON file → splits into chunks → embeds → stores in DB.
        /// Only called automatically when DB has no json_chunks yet.
        /// </summary>
        private async Task LoadJsonToDbAsync()
        {
            var jsonText = LoadJsonContext();

            var chunks = _textChunkHelper.ChunkText(jsonText);

            foreach (var chunk in chunks)
            {
                var embedding = await _bedrockService.GenerateEmbeddingAsync(chunk.Text);
                await _mongoRepository.SaveJsonChunkAsync(
                    chunk.Index,
                    chunk.Text,
                    embedding);
            }
        }

        /// <summary>
        /// Reads JSON file from Chat:JsonFilePath in appsettings.json.
        /// </summary>
        private string LoadJsonContext()
        {
            var filePath = _configuration["Chat:JsonFilePath"];

            if (string.IsNullOrWhiteSpace(filePath))
                throw new Exception("Chat:JsonFilePath is not configured in appsettings.json.");

            if (!File.Exists(filePath))
                throw new Exception($"JSON file not found at: {filePath}");

            var json = File.ReadAllText(filePath);

            try { JsonDocument.Parse(json); }
            catch { throw new Exception("The JSON file is not valid JSON."); }

            return json;
        }
    }
}