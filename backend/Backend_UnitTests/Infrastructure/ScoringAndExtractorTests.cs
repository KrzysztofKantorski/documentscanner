using Azure.AI.DocumentIntelligence;
using DocumentScanner.Domain.Exceptions;
using DocumentScanner.Infrastructure;
using DocumentScanner.Infrastructure.AI;
using DocumentScanner.Infrastructure.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Polly;
using Polly.Registry;
using System.Text;
using System.Text.Json;

namespace Backend_UnitTests.Infrastructure
{
    public sealed class ScoringAndExtractorTests
    {

        //Incorrect PDF headers must be rejected
        [Fact]
        public async Task ExtractTextAsync_ShouldRejectFakePdfHeader_BeforeCallingAzure()
        {
            //ARRANGE
            var clientMock = Substitute.For<DocumentIntelligenceClient>();

            var options = Options.Create(new DocumentIntelligenceOptions
            {
                Endpoint = "https://example.cognitiveservices.azure.com/"
            });

            var pipelineProvider = Substitute.For<ResiliencePipelineProvider<string>>();

            pipelineProvider.GetPipeline(DependencyInjection.AiResiliencePipelineKey)
                .Returns(ResiliencePipeline.Empty);

            var extractor = new AzureDocumentTextExtractor(
                clientMock,
                options,
                NullLogger<AzureDocumentTextExtractor>.Instance,
                pipelineProvider
            );

            //File has .pdf extension without magic bytes
            using var fakePdfStream = new MemoryStream(Encoding.UTF8.GetBytes("To nie jest prawdziwy PDF"));


            //ACT && ASSERT
            var ex = await Assert.ThrowsAsync<AiProcessingException>(() =>
                extractor.ExtractTextAsync(fakePdfStream, "fake.pdf"));


            Assert.Equal(AiErrorReason.InvalidDocument, ex.Reason);

            await clientMock.DidNotReceiveWithAnyArgs()
                .AnalyzeDocumentAsync(default, default!, default);
        }



        //OpenAI response deserialization
        [Fact]
        public void OpenAiMatchResponseDto_ShouldDeserializeValidStructuredOutputJson()
        {
            //ARRANGE - example response from OpenAI
            const string sampleJson = """
            {
              "matchScore": 78,
              "summary": "Kandydat spełnia większość wymagań technicznych na stanowisko .NET Developera.",
              "matchedSkills": ["C#", "ASP.NET Core", "PostgreSQL", "Git"],
              "missingSkills": ["Docker", "Azure"],
              "detailedFeedback": [
                {
                  "category": "Stack technologiczny",
                  "assessment": "Bardzo dobra znajomość C# i baz relacyjnych.",
                  "isPositive": true
                },
                {
                  "category": "Chmura i konteneryzacja",
                  "assessment": "Brak doświadczenia z Dockerem oraz usługami Azure.",
                  "isPositive": false
                }
              ]
            }
            """;


            //ACT
            var dto = JsonSerializer.Deserialize<OpenAiMatchResponseDto>(sampleJson);

            // Assert
            Assert.NotNull(dto);
            Assert.Equal(78, dto.MatchScore);
            Assert.Equal(4, dto.MatchedSkills.Count);
            Assert.Equal(2, dto.MissingSkills.Count);
            Assert.Equal(2, dto.DetailedFeedback.Count);
            Assert.True(dto.DetailedFeedback[0].IsPositive);
            Assert.False(dto.DetailedFeedback[1].IsPositive);
        }
    }
}
