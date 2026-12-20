using DocumentScanner.API.Dtos;
using DocumentScanner.Application.Applications;
using DocumentScanner.Application.Applications.Matching;
using DocumentScanner.Domain.Entities;
using DocumentScanner.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DocumentScanner.API.Controllers
{
    [ApiController]
    public class ApplicationsController : BaseApiController
    {
        private readonly ISender _sender;
        public ApplicationsController(ISender sender)
        {
            _sender = sender;
        }
        [HttpPost]
        public async Task<ActionResult<JobApplication>> SubmitApplication(
            [FromForm] SubmitApplicationRequestDto dto,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            CancellationToken cancellationToken)
        {
            await using var cvStream = dto.Cv?.OpenReadStream() ?? Stream.Null;

            var command = new Submit.Command
            {
                OfferId = dto.OfferId,
                FullName = dto.FullName,
                Email = dto.Email,
                Phone = dto.Phone,
                ProfileUrl = dto.ProfileUrl,
                Consent = dto.Consent,
                CvFileName = dto.Cv?.FileName ?? string.Empty,
                CvFileSize = dto.Cv?.Length ?? 0,
                CvContent = cvStream,
                IdempotencyKey = idempotencyKey
            };

            Submit.Result result;
            try
            {
                result = await _sender.Send(command, cancellationToken);
            }
            catch (ValidationException exception)
            {
                foreach (var failure in exception.Errors)
                {
                    ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
                }

                return ValidationProblem(ModelState);
            }

            return Created(
                $"/api/applications/{result.ApplicationId}",
                new SubmitApplicationResponseDto(result.ApplicationId));
        }




        //Simple ai integration test - analyze and evaluate cv.
        [HttpPost("evaluate")]
        public async Task<ActionResult<EvaluateCvResponseDto>> EvaluateCV(
            [FromForm] EvaluateCVRequestDto dto,
            CancellationToken cancellationToken
            )
        {
            if(dto.Cv is null || dto.Cv.Length == 0)
            {
                ModelState.AddModelError("cv", "Incorrect file.");
                return ValidationProblem(ModelState);
            }

            if(dto.JobDescription is null || dto.JobDescription.Length == 0)
            {
                ModelState.AddModelError("jobDescription", "Incorrect job description.");
                return ValidationProblem(ModelState);
            }

            await using var cvStream = dto.Cv.OpenReadStream();

            var command = new AnalyzeResumeMatch.Command
            {
                CvContent = cvStream,
                CvFileName = dto.Cv.FileName,
                JobDescription = dto.JobDescription
            };

            try
            {
                //Call handler
                var result = await _sender.Send(command, cancellationToken);

                //Map response to dto
                var response = new EvaluateCvResponseDto {

                    MatchScore = result.MatchScore,
                    Summary = result.Summary,
                    MatchedSkills = result.MatchedSkills,
                    MissingSkills = result.MissingSkills,
                    DetailedFeedback = result.DetailedFeedback
                        .Select(f => new SectionFeedbackResponseDto(
                            f.Category, f.Assessment, f.IsPositive)
                        ).ToList()
                };

                return Ok(response);
            }
            catch (AiProcessingException ex) {
                var statusCode = ex.Reason switch
                {
                    AiErrorReason.InvalidDocument or AiErrorReason.EmptyDocumentContent => StatusCodes.Status400BadRequest,
                    AiErrorReason.RateLimitExceeded => StatusCodes.Status429TooManyRequests,
                    AiErrorReason.InvalidModelResponse => StatusCodes.Status502BadGateway,
                    _ => StatusCodes.Status503ServiceUnavailable
                };

                return Problem(
                    title: ex.Reason.ToString(),
                    detail: ex.Message,
                    statusCode: statusCode);
            }
        }
    }
}
