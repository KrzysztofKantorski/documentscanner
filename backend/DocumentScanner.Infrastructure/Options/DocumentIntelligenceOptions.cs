using System.ComponentModel.DataAnnotations;

namespace DocumentScanner.Infrastructure.Options
{
    public sealed class DocumentIntelligenceOptions
    {
        public const string SectionName = "DocumentIntelligence";

        [Required, Url]
        public required string Endpoint { get; init; }

        [Required]
        public string ModelId { get; init; } = "prebuilt-read";

        [Range(1, 2000)]
        public int MaxPagesAllowed { get; init; } = 2;
    }
}
