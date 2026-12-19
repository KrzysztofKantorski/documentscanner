namespace DocumentScanner.Domain.Exceptions;

public enum AiErrorReason
{
    InvalidDocument,
    EmptyDocumentContent,
    RateLimitExceeded,
    ServiceUnavailable,
    InvalidModelResponse
}


public sealed class AiProcessingException : Exception
{
    public AiErrorReason Reason{get;}

    public AiProcessingException(AiErrorReason reason, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Reason = reason;
    }

}