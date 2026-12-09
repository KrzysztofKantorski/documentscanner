using DocumentScanner.Domain.Models.Matching;

namespace DocumentScanner.Application.Abstractions.AI
{
    public interface ICandidateScoringService
    {

        // Calculate match score based on job description and extracted text
        Task<MatchAnalysisResult> EvalueateMatchAsync(
            string resumeText,
            string jobDescsription,
            CancellationToken cancellationToken = default
        );
    }
}
