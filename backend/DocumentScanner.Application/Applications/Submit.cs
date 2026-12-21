using DocumentScanner.Domain.Entities;
using MediatR;


namespace DocumentScanner.Application.Applications
{
    public class Submit
    {
        public class Command : IRequest<Result>
        {
            public required string OfferId { get; init; }
            public required string FullName { get; init; }
            public required string Email { get; init; }
            public string? Phone { get; init; }
            public string? ProfileUrl { get; init; }
            public required bool Consent { get; init; }
            public required string CvFileName { get; init; }
            public required long CvFileSize { get; init; }
            public required Stream CvContent { get; init; }
            public string? IdempotencyKey { get; init; }
        }

        public record Result(string ApplicationId);

        public class Handler : IRequestHandler<Command, Result>
        {
            private readonly IApplicationRepository _repository;
            private readonly ICvFileStorage _cvFileStorage;

            public Handler(
                IApplicationRepository repository,
                ICvFileStorage cvFileStorage)
            {
                _repository = repository;
                _cvFileStorage = cvFileStorage;
            }

            public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            {
                if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
                {
                    var existingId = await _repository.FindApplicationIdByIdempotencyKeyAsync(
                        request.IdempotencyKey,
                        cancellationToken);

                    if (existingId is not null)
                    {
                        return new Result(existingId.Value.ToString("N"));
                    }
                }

                var applicationId = Guid.NewGuid();
                var cvStoragePath = await _cvFileStorage.SaveAsync(
                    applicationId,
                    request.CvContent,
                    cancellationToken);

                var application = new JobApplication
                {
                    Id = applicationId,
                    OfferId = request.OfferId,
                    FullName = request.FullName,
                    Email = request.Email,
                    Phone = request.Phone,
                    ProfileUrl = request.ProfileUrl,
                    ConsentAccepted = request.Consent,
                    CvFileName = request.CvFileName,
                    CvFileSize = request.CvFileSize,
                    CvStoragePath = cvStoragePath
                };

                var savedApplicationId = await _repository.SaveAsync(
                    application,
                    request.IdempotencyKey,
                    cancellationToken);

                if (savedApplicationId != application.Id)
                {
                    await _cvFileStorage.DeleteAsync(application.Id, CancellationToken.None);
                }

                return new Result(savedApplicationId.ToString("N"));
            }
        }
    }
}
