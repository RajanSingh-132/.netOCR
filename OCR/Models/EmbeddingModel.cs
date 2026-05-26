namespace OCR.Models
{
    public class EmbeddingModel
    {
        public string RawText { get; set; } = string.Empty;
        public string ExtractedJson { get; set; } = string.Empty;
        public float[] Embedding { get; set; } = Array.Empty<float>();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}