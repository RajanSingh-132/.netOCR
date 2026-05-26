namespace OCR.Models
{
    /// <summary>
    /// Request model for the Ask API.
    /// ConversationId groups messages into one conversation session.
    /// </summary>
    public class ChatRequest
    {
        public string ConversationId { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
    }

    /// <summary>
    /// Response model returned to the user.
    /// </summary>
    public class ChatResponse
    {
        public string ConversationId { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Single message in a conversation (user or assistant).
    /// </summary>
    public class ConversationMessage
    {
        public string Role { get; set; } = string.Empty;    // "user" or "assistant"
        public string Content { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}