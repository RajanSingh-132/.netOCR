using Amazon;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using System.Text;
using System.Text.Json;

namespace OCR.Services
{
    public class BedrockService
    {
        private readonly AmazonBedrockRuntimeClient _client;
        private readonly string _modelId;

        public BedrockService(IConfiguration configuration)
        {
            var accessKey = configuration["Bedrock:AccessKey"]
                ?? throw new ArgumentNullException("Bedrock:AccessKey");
            var secretKey = configuration["Bedrock:SecretKey"]
                ?? throw new ArgumentNullException("Bedrock:SecretKey");
            var region = configuration["Bedrock:Region"]
                ?? throw new ArgumentNullException("Bedrock:Region");

            _modelId = configuration["Bedrock:ModelId"]
                ?? throw new ArgumentNullException("Bedrock:ModelId");

            _client = new AmazonBedrockRuntimeClient(
                accessKey,
                secretKey,
                RegionEndpoint.GetBySystemName(region));
        }

        /// <summary>
        /// Generates a float[] embedding vector for the given text using AWS Bedrock Titan.
        /// </summary>
        public async Task<float[]> GenerateEmbeddingAsync(string text)
        {
            var body = JsonSerializer.Serialize(new { inputText = text });

            var request = new InvokeModelRequest
            {
                ModelId = _modelId,
                Body = new MemoryStream(Encoding.UTF8.GetBytes(body)),
                ContentType = "application/json",
                Accept = "application/json"
            };

            var response = await _client.InvokeModelAsync(request);

            using var reader = new StreamReader(response.Body);
            var responseBody = await reader.ReadToEndAsync();

            using var doc = JsonDocument.Parse(responseBody);
            var embeddingArray = doc.RootElement.GetProperty("embedding");

            return embeddingArray.EnumerateArray()
                .Select(e => e.GetSingle())
                .ToArray();
        }
    }
}