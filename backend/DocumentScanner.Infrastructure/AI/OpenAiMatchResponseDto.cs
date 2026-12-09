using System.Text.Json.Serialization;

namespace DocumentScanner.Infrastructure.AI
{
    internal sealed class OpenAiMatchResponseDto
    {
        [JsonPropertyName("matchScore")]
        public int MatchScore { get; init; }


        [JsonPropertyName("summary")]
        public string Summary { get; init; } = string.Empty;


        [JsonPropertyName("matchedSkills")]
        public List<string> MatchedSkills { get; init; } = [];


        [JsonPropertyName("missingSkills")]
        public List<string> MissingSkills { get; init; } = [];


        [JsonPropertyName("detailedFeedback")]
        public List<SectionFeedbackDto> DetailedFeedback { get; init; } = [];
    }
}
