using DocumentScanner.Application.Abstractions.AI;
using DocumentScanner.Application.Applications.Matching;
using DocumentScanner.Domain.Entities.Matching;
using DocumentScanner.Domain.Exceptions;
using DocumentScanner.Domain.Models.Matching;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Backend_UnitTests.Application
{
    public sealed class AnalyzeResumeMatchTests
    {
        private readonly IDocumentTextExtractor _extractorMock = Substitute.For<IDocumentTextExtractor>();
        private readonly ICandidateScoringService _scoringMock = Substitute.For<ICandidateScoringService>();
        private readonly AnalyzeResumeMatch.Handler _handler;

        public AnalyzeResumeMatchTests()
        {
            _handler = new AnalyzeResumeMatch.Handler(
                _extractorMock,
                _scoringMock,
                NullLogger<AnalyzeResumeMatch.Handler>.Instance);
        }



        [Fact]
        public async Task Handle_ShouldExtractTextAndPassItToScoringService()
        {
            //ARRANGE
            using var dummyStream = new MemoryStream([0x25, 0x50, 0x44, 0x46, 0x2D]);
            const string fileName = "cv_jan_kowalski.pdf";
            const string jobDescription = "Szukamy .NET Developera z PostgreSQL.";
            const string extractedCvText = "Jan Kowalski - .NET Developer, PostgreSQL, Git.";

            var expectedResult = new MatchAnalysisResult(
                matchScore: 85,
                summary: "Świetne dopasowanie do wymagań.",
                matchedSkills: [".NET", "PostgreSQL"],
                missingSkills: [],
                detailedFeedback: [new SectionFeedback("Technologie", "Zna wymagany stack", true)]
            );


            //Text extraction
            _extractorMock.ExtractTextAsync(dummyStream, fileName, Arg.Any<CancellationToken>())
                .Returns(new ExtractedDocument(extractedCvText, AnalyzedPagesCount: 1));

            //CV evalueation
            _scoringMock
                .EvaluateMatchAsync(extractedCvText, jobDescription, Arg.Any<CancellationToken>())
                .Returns(expectedResult);


            var command = new AnalyzeResumeMatch.Command
            {
                CvContent = dummyStream,
                CvFileName = fileName,
                JobDescription = jobDescription
            };


            //ACT
            var actualResult = await _handler.Handle(command, CancellationToken.None);


            //ASSERT
            Assert.Equal(85, actualResult.MatchScore);
            await _extractorMock.Received(1).ExtractTextAsync(dummyStream, fileName, Arg.Any<CancellationToken>());
            await _scoringMock.Received(1).EvaluateMatchAsync(extractedCvText, jobDescription, Arg.Any<CancellationToken>());
        }





        [Fact]
        public async Task Handle_ShouldNotCallScoringService_WhenExtractionFails()
        {

            //ARRANGE
            using var dummyStream = new MemoryStream();
            _extractorMock
                .ExtractTextAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new AiProcessingException(AiErrorReason.InvalidDocument, "Invalid PDF"));


            var command = new AnalyzeResumeMatch.Command
            {
                CvContent = dummyStream,
                CvFileName = "not_a_pdf.txt",
                JobDescription = "Oferta pracy"
            };

            //ACT && ASSERT
            await Assert.ThrowsAsync<AiProcessingException>(() =>
                _handler.Handle(command, CancellationToken.None));

            await _scoringMock.DidNotReceiveWithAnyArgs()
                .EvaluateMatchAsync(default!, default!, default);
        }
    }
}
