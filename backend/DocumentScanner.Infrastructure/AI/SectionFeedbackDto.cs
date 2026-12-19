using System.Text.Json.Serialization;

namespace DocumentScanner.Infrastructure.AI
{
    internal sealed class SectionFeedbackDto
    {
        [JsonPropertyName("category")]
        public string Category { get; init; } = string.Empty;


        [JsonPropertyName("assessment")]
        public string Assessment { get; init; } = string.Empty;


        [JsonPropertyName("isPositive")]
        public bool IsPositive { get; init; }
    }
}
