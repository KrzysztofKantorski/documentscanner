using DocumentScanner.Domain.Entities.Matching;
using DocumentScanner.Domain.Exceptions;
using DocumentScanner.Domain.Models.Matching;

namespace Backend_UnitTests.Domain
{
    public sealed class MatchAnalysisResultTests
    {

        //Score out of range 0-100
        [Theory]
        [InlineData(-1)]
        [InlineData(101)]
        [InlineData(999)]
        public void Constructor_ShouldThrowAiProcessingException_WhenScoreIsOutOfRange(int invalidScore)
        {
            //ACT && ASSERT
            var exception = Assert.Throws<AiProcessingException>(() =>
                new MatchAnalysisResult(
                    matchScore: invalidScore,
                    summary: "Poprawne podsumowanie",
                    matchedSkills: ["C#"],
                    missingSkills: ["Docker"],
                    detailedFeedback: []
                )
            );

            Assert.Equal(AiErrorReason.InvalidModelResponse, exception.Reason);
        }



        //Format skills
        [Fact]
        public void Constructor_ShouldNormalizeAndDeduplicateSkills()
        {

            //ARRANGE
            var matched = new[] { "  C# ", "c#", "PostgreSQL", "", "   " };
            var missing = new[] { "Docker", "DOCKER  " };


            //ACT
            var result = new MatchAnalysisResult(
                matchScore: 80,
                summary: "  Dobry kandydat.  ",
                matchedSkills: matched,
                missingSkills: missing,
                detailedFeedback: [new SectionFeedback("Stack", "Dobra znajomość .NET", true)]
            );

            //ASSERT
            Assert.Equal(80, result.MatchScore);
            Assert.Equal("Dobry kandydat.", result.Summary);
            Assert.Equal(["C#", "PostgreSQL"], result.MatchedSkills);
            Assert.Single(result.MissingSkills);
            Assert.Equal("Docker", result.MissingSkills[0]);
        }
    }
}
