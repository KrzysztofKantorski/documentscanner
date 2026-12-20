using DocumentScanner.Application.Applications;
using DocumentScanner.Domain.Entities;
using NSubstitute;

namespace Backend_UnitTests.Applications;

public sealed class SubmitHandlerTests
{
    [Fact]
    public async Task Handle_SavesCvAndApplicationMetadata()
    {
        var repository = Substitute.For<IApplicationRepository>();
        var idempotencyStore = Substitute.For<IIdempotencyStore>();
        var cvFileStorage = Substitute.For<ICvFileStorage>();
        var cvContent = new MemoryStream([0x25, 0x50, 0x44, 0x46, 0x2D]);
        JobApplication? savedApplication = null;

        cvFileStorage
            .SaveAsync(Arg.Any<Guid>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns("application-cv.pdf");
        repository
            .SaveAsync(
                Arg.Do<JobApplication>(application => savedApplication = application),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var handler = new Submit.Handler(repository, idempotencyStore, cvFileStorage);
        var command = new Submit.Command
        {
            OfferId = "offer-1",
            FullName = "Anna Nowak",
            Email = "anna@example.com",
            Consent = true,
            CvFileName = "cv.pdf",
            CvFileSize = cvContent.Length,
            CvContent = cvContent
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(savedApplication);
        Assert.Equal("application-cv.pdf", savedApplication.CvStoragePath);
        Assert.Equal(command.FullName, savedApplication.FullName);
        Assert.Equal(savedApplication.Id.ToString("N"), result.ApplicationId);
        await cvFileStorage.Received(1).SaveAsync(
            savedApplication.Id,
            cvContent,
            CancellationToken.None);
        await repository.Received(1).SaveAsync(savedApplication, CancellationToken.None);
    }
}
