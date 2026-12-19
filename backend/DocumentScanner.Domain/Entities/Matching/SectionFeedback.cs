using DocumentScanner.Domain.Exceptions;

namespace DocumentScanner.Domain.Entities.Matching;

public sealed class SectionFeedback
{
    public string Category { get; private set; }
    public string Assessment { get; private set; }
    public bool IsPositive { get; private set; }


    public SectionFeedback(string category, string assessment, bool isPositive)
    {
        if(string.IsNullOrWhiteSpace(category) || category.Length > 100)
        {
           throw new AiProcessingException(
                AiErrorReason.InvalidModelResponse,
                "Incorrect category name.");
        }

        if(string.IsNullOrWhiteSpace(assessment) || assessment.Length > 1000)
        {
             throw new AiProcessingException(
                AiErrorReason.InvalidModelResponse,
                "Incorrect assessment content.");
        }


        Category = category.Trim();
        Assessment = assessment.Trim();
        IsPositive = isPositive;
    }
}