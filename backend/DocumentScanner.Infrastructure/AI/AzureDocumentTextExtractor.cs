using Azure;
using Azure.AI.DocumentIntelligence;
using DocumentScanner.Application.Abstractions.AI;
using DocumentScanner.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DocumentScanner.Domain.Exceptions;
using Polly;
using Polly.Registry;



namespace DocumentScanner.Infrastructure.AI
{
    public sealed class AzureDocumentTextExtractor : IDocumentTextExtractor
    {
        private static readonly byte[] PdfMagicBytes = "%PDF-"u8.ToArray();

        private readonly DocumentIntelligenceClient _client;
        private readonly DocumentIntelligenceOptions _options;
        private readonly ILogger<AzureDocumentTextExtractor> _logger;

        private readonly ResiliencePipeline _resiliencePipeline;


        public AzureDocumentTextExtractor(
            DocumentIntelligenceClient client, 
            IOptions<DocumentIntelligenceOptions> options,
            ILogger<AzureDocumentTextExtractor> logger,
            ResiliencePipelineProvider<string> pipelineProvider
            )
        {
            _client = client;
            _options = options.Value;
            _logger = logger;
            _resiliencePipeline = pipelineProvider.GetPipeline(DependencyInjection.AiResiliencePipelineKey);
        }



        public async Task<ExtractedDocument> ExtractTextAsync(Stream pdfStream, string fileName, CancellationToken cancellationToken = default)
        {


            if(pdfStream is null)
            {
                throw new AiProcessingException(
                    AiErrorReason.InvalidDocument,
                    $"Incorrect pdf file");
            }


            //Check file type
            if (string.IsNullOrWhiteSpace(fileName) || !fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                throw new AiProcessingException(
                    AiErrorReason.InvalidDocument,
                    $"Only valid PDF files are supported. Received: '{fileName}'.");
            }


            if(pdfStream.CanSeek)
            {
                if(pdfStream.Length == 0)
                {
                    throw new AiProcessingException(
                        AiErrorReason.InvalidDocument,
                        "Uploaded PDF stream is empty.");
                }

                pdfStream.Position = 0;
            }



            //Convert pdf stream to binary data
            BinaryData documentData = await BinaryData.FromStreamAsync(pdfStream, cancellationToken);

            if(!HasValidPdfHeader(documentData.ToMemory().Span))
            {
                throw new AiProcessingException(
                    AiErrorReason.InvalidDocument,
                    "The uploaded file does not have a valid PDF header.");
            }

            try
            {
                _logger.LogInformation(
                    "Starting Document Intelligence analysis for '{FileName}' using model '{ModelId}'",
                    fileName,
                    _options.ModelId
                );

                //For F0 tier there should be max 2 pages - next pages will be ignored with no exception
                string pageRange = $"1-{_options.MaxPagesAllowed}";

                var analyzeOptions = new AnalyzeDocumentOptions(_options.ModelId, documentData)
                {
                    Pages = pageRange
                };


                //Document Intelligence text extraction
                Operation<AnalyzeResult> operation = await _resiliencePipeline.ExecuteAsync(
                    async ct => await _client.AnalyzeDocumentAsync(
                         WaitUntil.Completed,
                         analyzeOptions,
                         cancellationToken: ct),
                    cancellationToken);


                //Get extracted text
                AnalyzeResult result = operation.Value;
                int analyzedPages = result.Pages?.Count ?? 0;

                if (string.IsNullOrWhiteSpace(result.Content))
                {
                    throw new AiProcessingException(
                        AiErrorReason.EmptyDocumentContent,
                        "Document Intelligence extracted no text from the provided PDF.");
                }


                _logger.LogInformation(
                     "Successfully extracted {CharCount} characters from {PageCount} page(s) of '{FileName}'.",
                     result.Content.Length,
                     analyzedPages,
                     fileName
                );


                return new ExtractedDocument(
                    RawText: result.Content.Trim(),
                    AnalyzedPagesCount: analyzedPages
                );


            }


            catch (AiProcessingException)
            {
                throw;
            }


            //Too many requests
            catch(RequestFailedException ex) when  (ex.Status == 429)
            {
                _logger.LogWarning(ex, "Document Intelligence rate limit exceeded (HTTP 429).");

                throw new AiProcessingException(
                    AiErrorReason.RateLimitExceeded,
                    "Document analysis service rate limit exceeded.",
                    ex
                );
            }


            //Bad request
            catch (RequestFailedException ex) when (ex.Status is 400 or 422)
            {
                _logger.LogWarning(ex, "Document Intelligence rejected the document (HTTP {Status}).", ex.Status);

                throw new AiProcessingException(
                    AiErrorReason.InvalidDocument,
                    "The provided PDF document could not be processed by Document Intelligence.",
                    ex
                );
            }

            catch (RequestFailedException ex)
            {
                _logger.LogError(ex, "Azure Document Intelligence failed with HTTP {Status}.", ex.Status);

                throw new AiProcessingException(
                    AiErrorReason.ServiceUnavailable,
                    "Document analysis service is currently unavailable.",
                    ex
                );
            }


        }




        //Check PDF magic bytes
        private static bool HasValidPdfHeader(ReadOnlySpan<byte> fileBytes)
        {
            return fileBytes.Length >= PdfMagicBytes.Length &&
               fileBytes[..PdfMagicBytes.Length].SequenceEqual(PdfMagicBytes);
        }
    }
}
