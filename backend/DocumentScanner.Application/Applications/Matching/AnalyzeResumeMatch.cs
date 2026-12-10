using DocumentScanner.Application.Abstractions.AI;
using DocumentScanner.Domain.Exceptions;
using DocumentScanner.Domain.Models.Matching;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DocumentScanner.Application.Applications.Matching
{
    public class AnalyzeResumeMatch
    {
        
        public sealed record Command: IRequest<MatchAnalysisResult>
        {
            public required Stream CvContent { get; init; }
            public required string CvFileName { get; init; }
            public required string JobDescription { get; init; }
        }



        public sealed class Handler : IRequestHandler<Command, MatchAnalysisResult>
        {
            private readonly IDocumentTextExtractor _documentTextExtractor;
            private readonly ICandidateScoringService _candidateScoringService;
            private readonly ILogger<Handler> _logger;

            public Handler(
                IDocumentTextExtractor documentTextExtractor,
                ICandidateScoringService candidateScoringService,
                ILogger<Handler> logger)
            {
                _documentTextExtractor = documentTextExtractor;
                _candidateScoringService = candidateScoringService;
                _logger = logger;
            }

            public async Task<MatchAnalysisResult> Handle(Command request, CancellationToken cancellationToken)
            {


                if (string.IsNullOrWhiteSpace(request.JobDescription))
                {
                    throw new AiProcessingException(
                        AiErrorReason.InvalidDocument,
                        "Job description cannot be empty.");
                }

                _logger.LogInformation(
                    "Starting resume match analysis workflow for file '{FileName}'.",
                    request.CvFileName
                );

                //Extract text from PDF
                ExtractedDocument extractedDocument = await _documentTextExtractor.ExtractTextAsync(
                    request.CvContent, request.CvFileName, cancellationToken
                );

                _logger.LogInformation(
                    "Extracted {CharCount} characters across {PagesCount} page(s). Proceeding to candidate scoring.",
                    extractedDocument.RawText.Length,
                    extractedDocument.AnalyzedPagesCount
                );



                //CV evaluation
                MatchAnalysisResult analysisResult = await _candidateScoringService.EvalueateMatchAsync(
                    extractedDocument.RawText, request.JobDescription, cancellationToken);

                _logger.LogInformation(
                    "Resume match analysis finished for '{FileName}' with score {MatchScore}/100.",
                    request.CvFileName,
                    analysisResult.MatchScore
                );

                return analysisResult;
            }

        }


    }
}

