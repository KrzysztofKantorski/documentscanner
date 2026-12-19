namespace DocumentScanner.Application.Abstractions.AI;

public interface IDocumentTextExtractor
{

    // Extract text from PDF passed in stream
    Task<ExtractedDocument> ExtractTextAsync(Stream pdfStream, string fileName, CancellationToken cancellationToken = default);
}