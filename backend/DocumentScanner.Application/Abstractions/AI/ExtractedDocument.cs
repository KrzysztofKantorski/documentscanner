
namespace DocumentScanner.Application.Abstractions.AI;

public sealed record ExtractedDocument(
    string RawText,
    int AnalyzedPagesCount);