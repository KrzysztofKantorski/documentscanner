using DocumentScanner.Application.Applications;

namespace Backend_UnitTests.Applications;

public sealed class SubmitCommandValidatorTests
{
    private readonly SubmitCommandValidator _validator = new();

    [Fact]
    public async Task ValidateAsync_AcceptsValidApplication()
    {
        var result = await _validator.ValidateAsync(CreateCommand());

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_RejectsInvalidApplicationFields()
    {
        var command = CreateCommand(invalid: true);

        var result = await _validator.ValidateAsync(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.OfferId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.FullName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.Email));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.Phone));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.ProfileUrl));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.Consent));
    }

    [Fact]
    public async Task ValidateAsync_AcceptsCvAtMaximumSize()
    {
        var command = CreateCommand(cvFileSize: SubmitCommandValidator.MaxCvFileSizeBytes);

        var result = await _validator.ValidateAsync(command);

        Assert.DoesNotContain(result.Errors, error => error.PropertyName == nameof(Submit.Command.CvFileSize));
    }

    [Fact]
    public async Task ValidateAsync_RejectsCvAboveMaximumSize()
    {
        var command = CreateCommand(cvFileSize: SubmitCommandValidator.MaxCvFileSizeBytes + 1);

        var result = await _validator.ValidateAsync(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.CvFileSize));
    }

    [Fact]
    public async Task ValidateAsync_RejectsMissingOrNonPdfCv()
    {
        var missingFile = CreateCommand(cvFileName: string.Empty, cvFileSize: 0);
        var nonPdfFile = CreateCommand(cvFileName: "cv.docx");

        var missingFileResult = await _validator.ValidateAsync(missingFile);
        var nonPdfResult = await _validator.ValidateAsync(nonPdfFile);

        Assert.Contains(
            missingFileResult.Errors,
            error => error.PropertyName == nameof(Submit.Command.CvFileSize));
        Assert.Contains(
            missingFileResult.Errors,
            error => error.PropertyName == nameof(Submit.Command.CvFileName));
        Assert.Contains(
            nonPdfResult.Errors,
            error => error.PropertyName == nameof(Submit.Command.CvFileName));
    }

    [Fact]
    public async Task ValidateAsync_AcceptsFormattedPhoneNumber()
    {
        var result = await _validator.ValidateAsync(CreateCommand(phone: "+48 (600) 100-200"));

        Assert.DoesNotContain(result.Errors, error => error.PropertyName == nameof(Submit.Command.Phone));
    }

    [Theory]
    [InlineData("abcdefghi")]
    [InlineData("1234567890123456")]
    public async Task ValidateAsync_RejectsPhoneWithoutNineToFifteenDigits(string phone)
    {
        var result = await _validator.ValidateAsync(CreateCommand(phone: phone));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(Submit.Command.Phone));
    }

    private static Submit.Command CreateCommand(
        bool invalid = false,
        long cvFileSize = 1024,
        string cvFileName = "cv.pdf",
        string? phone = null) => new()
    {
        OfferId = invalid ? " " : "offer-1",
        FullName = invalid ? "" : "Anna Nowak",
        Email = invalid ? "not-an-email" : "anna@example.com",
        Phone = phone ?? (invalid ? "123" : "123456789"),
        ProfileUrl = invalid ? "invalid-url" : "https://www.linkedin.com/in/anna-nowak",
        Consent = !invalid,
        CvFileName = cvFileName,
        CvFileSize = cvFileSize,
        CvContent = new MemoryStream()
    };
}
