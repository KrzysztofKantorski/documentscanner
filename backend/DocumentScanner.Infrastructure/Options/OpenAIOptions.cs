using System.ComponentModel.DataAnnotations;

namespace DocumentScanner.Infrastructure.Options
{
    public sealed class OpenAIOptions
    {
        public const string SectionName = "OpenAI";

        [Required, Url]
        public required string Endpoint { get; init; }

        [Required]
        public required string DeploymentName { get; init; }

        [Range(0.0, 1.0)]
        public float Temperature { get; init; } = 0.1f;

    }
}
