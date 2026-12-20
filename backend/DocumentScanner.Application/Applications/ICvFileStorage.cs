namespace DocumentScanner.Application.Applications;

public interface ICvFileStorage
{
    Task<string> SaveAsync(Guid applicationId, Stream content, CancellationToken cancellationToken);
}
