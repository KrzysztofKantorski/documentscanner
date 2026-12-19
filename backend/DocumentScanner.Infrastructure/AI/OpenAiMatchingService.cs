using DocumentScanner.Application.Abstractions.AI;
using DocumentScanner.Domain.Entities.Matching;
using DocumentScanner.Domain.Exceptions;
using DocumentScanner.Domain.Models.Matching;
using DocumentScanner.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using System.ClientModel;
using System.Text.Json;
using Polly;
using Polly.Registry;

namespace DocumentScanner.Infrastructure.AI
{
    public sealed class OpenAiMatchingService : ICandidateScoringService
    {
        private const int MaxInputCharacters = 25000;

        //Case sensitivity
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly ChatClient _chatClient;
        private readonly OpenAIOptions _options;
        private readonly ILogger<OpenAiMatchingService> _logger;

        private readonly ResiliencePipeline _resiliencePipeline;



        public OpenAiMatchingService(
            ChatClient chatClient, 
            IOptions<OpenAIOptions> options, 
            ILogger<OpenAiMatchingService> logger,
            ResiliencePipelineProvider<string> pipelineProvider
            )
        {
            _chatClient = chatClient;
            _options = options.Value;
            _logger = logger;
            _resiliencePipeline = pipelineProvider.GetPipeline(DependencyInjection.AiResiliencePipelineKey);
        }

        public async Task<MatchAnalysisResult> EvaluateMatchAsync(string resumeText, string jobDescription, CancellationToken cancellationToken = default)
        {


            //Resume text
            if (string.IsNullOrWhiteSpace(resumeText))
            {
                throw new AiProcessingException(
                    AiErrorReason.EmptyDocumentContent,
                    "Resume text cannot be empty when evaluating candidate match."
                );
            }

            //Job description
            if (string.IsNullOrWhiteSpace(jobDescription))
            {
                throw new AiProcessingException(
                    AiErrorReason.InvalidDocument,
                    "Job description cannot be empty when evaluating candidate match.");
            }



            //Secure token limits
            string normalizedResume = TruncateIfNeeded(resumeText.Trim(), MaxInputCharacters);
            string normalizedJob = TruncateIfNeeded(jobDescription.Trim(), MaxInputCharacters);


            //Configure request with JSON strict schema
            var completionOptions = new ChatCompletionOptions
            {
                Temperature = _options.Temperature,
                MaxOutputTokenCount = 1200,
                ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                jsonSchemaFormatName: CandidateScoringSchema.SchemaName,
                jsonSchema: CandidateScoringSchema.JsonSchema,
                jsonSchemaIsStrict: true)
            };



            //Used XML format to separate data from instructions
            string userPrompt = 
            $"""
                Analyze the candidate's resume against the job description below.

                <job_description>
                    {normalizedJob}
                </job_description>

                <resume>
                    {normalizedResume}
                </resume>
             """;


            List<ChatMessage> messages =
            [
                new SystemChatMessage(CandidateScoringSchema.SystemPrompt),
                new UserChatMessage(userPrompt)
            ];

            try
            {
                _logger.LogInformation(
                    "Sending ATS evaluation request to Azure OpenAI deployment '{DeploymentName}'.",
                    _options.DeploymentName
                );


                //Execute prompt
                ClientResult<ChatCompletion> response = await _resiliencePipeline.ExecuteAsync(
                    async ct => await _chatClient.CompleteChatAsync(
                         messages,
                         completionOptions,
                         ct),
                    cancellationToken);


                //Get output
                ChatCompletion completion = response.Value;


                //Check why model stopped generating


                //Safety filter
                if(completion.FinishReason == ChatFinishReason.ContentFilter)
                {
                    _logger.LogWarning("Azure OpenAI triggered content filter during resume evaluation.");

                    throw new AiProcessingException(
                        AiErrorReason.InvalidModelResponse,
                        "The evaluation request was blocked by the AI content safety filter."
                    );
                }


                //Token limit was exceeded
                if(completion.FinishReason == ChatFinishReason.Length)
                {
                    _logger.LogWarning("Azure OpenAI response was truncated due to max token limit.");

                    throw new AiProcessingException(
                        AiErrorReason.InvalidModelResponse,
                        "The AI model response was incomplete due to length limits."
                    );
                }


                string rawJson = string.Concat(
                    completion.Content
                        .Select(part => part.Text)
                        .Where(text => !string.IsNullOrWhiteSpace(text))
                );


                if (string.IsNullOrWhiteSpace(rawJson))
                {
                    throw new AiProcessingException(
                        AiErrorReason.InvalidModelResponse,
                        "Azure OpenAI returned an empty response."
                    );
                }



                //Deserialize to DTO
                OpenAiMatchResponseDto? dto = JsonSerializer.Deserialize<OpenAiMatchResponseDto>(rawJson, JsonOptions);

                if (dto is null)
                {
                    throw new AiProcessingException(
                        AiErrorReason.InvalidModelResponse,
                        "Failed to deserialize structured output from Azure OpenAI."
                    );
                }



                //Create domain objects
                var feedbackItems = dto.DetailedFeedback
                    .Select(item => new SectionFeedback(item.Category, item.Assessment, item.IsPositive))
                    .ToList();

                var result = new MatchAnalysisResult(
                    matchScore: dto.MatchScore,
                    summary: dto.Summary,
                    matchedSkills: dto.MatchedSkills,
                    missingSkills: dto.MissingSkills,
                    detailedFeedback: feedbackItems
                );

                _logger.LogInformation(
                    "ATS evaluation completed successfully. MatchScore: {MatchScore}/100.",
                    result.MatchScore
                );


                return result;
            }


            catch(AiProcessingException) 
            {
                throw;
            }


            //Model returned incorrect JSON
            catch(JsonException ex)
            {
                _logger.LogError(ex, "Failed to parse JSON returned by Azure OpenAI.");

                throw new AiProcessingException(
                    AiErrorReason.InvalidModelResponse,
                    "AI model returned incorrect JSON data.",
                    ex
                );
            }


            //Rate limit exceeded
            catch (ClientResultException ex) when (ex.Status == 429)
            {
                _logger.LogWarning(ex, "Azure OpenAI rate limit exceeded (HTTP 429).");

                throw new AiProcessingException(
                    AiErrorReason.RateLimitExceeded,
                    "AI scoring service rate limit exceeded",
                    ex
                );
            }


            //Bad request 
            catch (ClientResultException ex) when (ex.Status == 400)
            {
                _logger.LogError(ex, "Azure OpenAI rejected the request (HTTP 400).");

                throw new AiProcessingException(
                    AiErrorReason.InvalidModelResponse,
                    "AI scoring request was rejected by the model endpoint.",
                    ex
                );
            }


            catch (ClientResultException ex)
            {
                _logger.LogError(ex, "Azure OpenAI failed with HTTP {Status}.", ex.Status);

                throw new AiProcessingException(
                    AiErrorReason.ServiceUnavailable,
                    "AI scoring service is unavailable.",
                    ex
                );
            }
        }


        private static string TruncateIfNeeded(string text, int maxLength)
        {
            return text.Length <= maxLength ? text : text[..maxLength];
        }
    }
}
