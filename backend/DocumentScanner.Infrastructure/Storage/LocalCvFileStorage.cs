using DocumentScanner.Application.Applications;
using Microsoft.Extensions.Hosting;

namespace DocumentScanner.Infrastructure.Storage;

public sealed class LocalCvFileStorage(IHostEnvironment environment) : ICvFileStorage
{
    private readonly string _directory =
        Path.Combine(environment.ContentRootPath, "App_Data", "cvs");

    public async Task<string> SaveAsync(
        Guid applicationId,
        Stream content,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);

        var fileName = $"{applicationId:N}.pdf";
        var path = Path.Combine(_directory, fileName);

        await using var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(file, cancellationToken);
        return fileName;
    }

    public Task DeleteAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(Path.Combine(_directory, $"{applicationId:N}.pdf"));
        return Task.CompletedTask;
    }
}
