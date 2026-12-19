namespace DocumentScanner.API.Dtos
{
    public record EvaluateCvResponseDto
    {
        public int MatchScore { get; init; }
        public string Summary { get; init; } = string.Empty;
        public IReadOnlyList<string> MatchedSkills { get; init; } = [];
        public IReadOnlyList<string> MissingSkills { get; init; } = [];
        public IReadOnlyList<SectionFeedbackResponseDto> DetailedFeedback { get; init; } = [];
    }

    public record SectionFeedbackResponseDto(
        string Category,
        string Assessment,
        bool IsPositive);

}
