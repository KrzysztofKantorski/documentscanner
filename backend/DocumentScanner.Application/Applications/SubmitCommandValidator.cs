using System.Text.RegularExpressions;
using FluentValidation;

namespace DocumentScanner.Application.Applications;

public sealed class SubmitCommandValidator : AbstractValidator<Submit.Command>
{
    public const long MaxCvFileSizeBytes = 4L * 1024 * 1024;

    public SubmitCommandValidator()
    {
        RuleFor(command => command.OfferId)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Select a job offer.");

        RuleFor(command => command.FullName)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Enter your full name.");

        RuleFor(command => command.Email)
            .NotEmpty()
            .WithMessage("Enter an email address.")
            .EmailAddress()
            .WithMessage("Enter a valid email address.");

        RuleFor(command => command.Phone)
            .Must(value => string.IsNullOrWhiteSpace(value) ||
                Regex.IsMatch(value, @"^\+?[0-9](?:[\s\-()]*[0-9]){8,14}$"))
            .WithMessage("Enter a phone number containing 9 to 15 digits.");

        RuleFor(command => command.ProfileUrl)
            .Must(value => string.IsNullOrWhiteSpace(value) || 
                (Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            .WithMessage("Enter a valid professional profile URL.");

        RuleFor(command => command.Consent)
            .Equal(true)
            .WithMessage("Consent is required to process your CV.");

        RuleFor(command => command.CvFileSize)
            .InclusiveBetween(1, MaxCvFileSizeBytes)
            .WithMessage("The CV file must be between 1 byte and 4 MB.");

        RuleFor(command => command.CvFileName)
            .Must(fileName => string.Equals(
                Path.GetExtension(fileName),
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("The CV file must be a PDF.");
    }
}
