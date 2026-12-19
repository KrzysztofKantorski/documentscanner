namespace DocumentScanner.API.Dtos
{
    public record EvaluateCVRequestDto
    {
        public IFormFile? Cv { get; init; }
        public string JobDescription { get; init; } = string.Empty;
    }
}
