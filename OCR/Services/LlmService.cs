using System.Text;
using System.Text.Json;

namespace OCR.Services
{
    public class LlmService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _baseUrl;
        private readonly string _model;

        private static readonly string ExtractionSystemPrompt = @"
You are an expert JSON extraction engine.
STRICT RULES:
- Return ONLY valid JSON
- No markdown, no explanation, no comments, no extra text
- Preserve exact values from the document
- Use objects for single values
- Use arrays ONLY for repeating sections
- Do not create nested empty arrays
- Use empty string for missing values
- Do not hallucinate fields
- Keep clean JSON structure
";

        private static readonly string ChatSystemPrompt = @"
You are OrderBot, a friendly and accurate transport order assistant.
Answer only from the provided context. Never hallucinate.
Never use markdown formatting. Return clean plain text only.
";

        public LlmService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["Groq:ApiKey"]
                ?? throw new ArgumentNullException("Groq:ApiKey");
            _baseUrl = configuration["Groq:BaseUrl"]
                ?? "https://api.groq.com";
            _model = configuration["Groq:Model"]
                ?? "llama-3.3-70b-versatile";
        }

        /// <summary>
        /// Used by Upload API — returns validated JSON string.
        /// </summary>
        public async Task<string> AskGroqAsync(string prompt)
        {
            var payload = new
            {
                model = _model,
                temperature = 0,
                response_format = new { type = "json_object" },
                messages = new[]
                {
                    new { role = "system", content = ExtractionSystemPrompt.Trim() },
                    new { role = "user",   content = prompt }
                }
            };

            var responseBody = await SendRequestAsync(payload);

            using var doc = JsonDocument.Parse(responseBody);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
                throw new Exception("Empty response from Groq model.");

            // Strip markdown fences if present
            content = content
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            // Validate JSON
            JsonDocument.Parse(content);

            return content;
        }

        /// <summary>
        /// Used by Ask/Chat API — returns plain text answer (not JSON).
        /// </summary>
        public async Task<string> AskGroqPlainAsync(string prompt)
        {
            var payload = new
            {
                model = _model,
                temperature = 0.2, // slight warmth for conversational feel
                messages = new[]
                {
                    new { role = "system", content = ChatSystemPrompt.Trim() },
                    new { role = "user",   content = prompt }
                }
            };

            var responseBody = await SendRequestAsync(payload);

            using var doc = JsonDocument.Parse(responseBody);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
                throw new Exception("Empty response from Groq model.");

            return content.Trim();
        }

        /// <summary>
        /// Shared HTTP request sender for both methods.
        /// </summary>
        private async Task<string> SendRequestAsync(object payload)
        {
            var json = JsonSerializer.Serialize(payload);
            var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{_baseUrl}/openai/v1/chat/completions")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _apiKey);

            var response = await _httpClient.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Groq API error {response.StatusCode}: {responseBody}");

            return responseBody;
        }
    }
}