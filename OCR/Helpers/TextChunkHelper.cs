using OCR.Models;

namespace OCR.Helpers
{
    public class TextChunkHelper
    {
        private const int DefaultChunkSize = 800;
        private const int DefaultOverlap = 80;

        /// <summary>
        /// Splits text into overlapping chunks of 800 words each.
        /// Overlap ensures context is not lost between chunks.
        /// </summary>
        public List<ChunkModel> ChunkText(
            string text,
            int chunkSize = DefaultChunkSize,
            int overlap = DefaultOverlap)
        {
            var chunks = new List<ChunkModel>();

            if (string.IsNullOrWhiteSpace(text))
                return chunks;

            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int index = 0;
            int chunkIndex = 0;

            while (index < words.Length)
            {
                var chunkWords = words.Skip(index).Take(chunkSize).ToArray();

                chunks.Add(new ChunkModel
                {
                    Index = chunkIndex++,
                    Text = string.Join(" ", chunkWords)
                });

                // Move forward by chunkSize minus overlap
                index += chunkSize - overlap;
            }

            return chunks;
        }
    }
}