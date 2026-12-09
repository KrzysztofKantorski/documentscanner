using DocumentScanner.Domain.Entities.Matching;
using DocumentScanner.Domain.Exceptions;


namespace DocumentScanner.Domain.Models.Matching;

public sealed class MatchAnalysisResult{


    public int MatchScore {get; private set;}
    public string Summary {get; private set;}
    public IReadOnlyList<string> MatchedSkills{get; private set;}
    public IReadOnlyList<string> MissingSkills{get; private set;}
    public IReadOnlyList<SectionFeedback> DetailedFeedback { get; private set; }



    public MatchAnalysisResult(
        int matchScore, string summary, IEnumerable<string>? matchedSkills, 
        IEnumerable<string>? missingSkills, IEnumerable<SectionFeedback>? detailedFeedback
    )
    {
        if(matchScore <0 || matchScore >100)
        {
            throw new AiProcessingException(AiErrorReason.InvalidModelResponse, 
                $"MatchScore must be between 0 and 100. Received: {matchScore}.");
        }

        if (string.IsNullOrWhiteSpace(summary) || summary.Length > 100)
        {
            throw new AiProcessingException(AiErrorReason.InvalidModelResponse,
                $"Incorrect summary content. Recieved: {summary}");
        }

        MatchScore = matchScore;
        Summary = summary.Trim();
        MatchedSkills = NormalizeSkills(matchedSkills);
        MissingSkills = NormalizeSkills(missingSkills);
        DetailedFeedback = (detailedFeedback ?? []).ToList().AsReadOnly();
    }


    private static IReadOnlyList<string> NormalizeSkills(IEnumerable<string>? skills)
    {
        return (skills ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()
            .AsReadOnly();
    }

}