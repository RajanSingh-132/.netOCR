using OCR.Prompts;

namespace OCR.Services
{
    public class PromptService
    {
        /// <summary>
        /// Builds the dynamic extraction prompt for the uploaded document text.
        /// </summary>
        public string BuildExtractionPrompt(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Text cannot be empty when building prompt.");

            return RagPrompt.DynamicExtractionPrompt(text);
        }
    }
}