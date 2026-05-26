using OCR.Helpers;
using OCR.Repositories;
using System.Text.Json;

namespace OCR.Services
{
    public class RagService
    {
        private readonly PdfService _pdfService;
        private readonly PromptService _promptService;
        private readonly LlmService _llmService;
        private readonly BedrockService _bedrockService;
        private readonly MongoRepository _mongoRepository;
        private readonly TextChunkHelper _textChunkHelper;

        public RagService(
            PdfService pdfService,
            PromptService promptService,
            LlmService llmService,
            BedrockService bedrockService,
            MongoRepository mongoRepository,
            TextChunkHelper textChunkHelper)
        {
            _pdfService = pdfService;
            _promptService = promptService;
            _llmService = llmService;
            _bedrockService = bedrockService;
            _mongoRepository = mongoRepository;
            _textChunkHelper = textChunkHelper;
        }

        /// <summary>
        /// Full upload pipeline:
        /// 1. Extract raw text from file
        /// 2. Delete all old chunks + extracted_json
        /// 3. Split into 800-word chunks
        /// 4. Each chunk → embed → save to ocr_db (no file_id)
        /// 5. Full text → Groq → extracted JSON
        /// 6. Save extracted JSON to ocr_db (no file_id)
        /// 7. Return JSON to user
        /// </summary>
        public async Task<Dictionary<string, object>> ProcessUploadAsync(IFormFile file)
        {
            // Step 1: Extract raw text
            var rawText = await _pdfService.ExtractTextAsync(file);
            if (string.IsNullOrWhiteSpace(rawText))
                throw new Exception("No text could be extracted from the uploaded file.");

            // Step 2: Delete all old data
            await _mongoRepository.DeleteAllAsync();

            // Step 3: Split into 800-word chunks
            var chunks = _textChunkHelper.ChunkText(rawText);
            if (chunks.Count == 0)
                throw new Exception("Text could not be split into chunks.");

            // Step 4: Embed each chunk + save (no file_id)
            foreach (var chunk in chunks)
            {
                var embedding = await _bedrockService.GenerateEmbeddingAsync(chunk.Text);
                await _mongoRepository.SaveChunkAsync(
                    chunk.Index,
                    chunk.Text,
                    embedding);
            }

            // Step 5: Send full text to Groq
            var prompt = _promptService.BuildExtractionPrompt(rawText);
            var extractedJson = await _llmService.AskGroqAsync(prompt);

            // Step 6: Save extracted JSON (no file_id)
            await _mongoRepository.SaveExtractedJsonAsync(extractedJson);

            // Step 7: Return parsed JSON
            return JsonSerializer.Deserialize<Dictionary<string, object>>(extractedJson)
                ?? throw new Exception("Failed to parse extracted JSON.");
        }
    }
}