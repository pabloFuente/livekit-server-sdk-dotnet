using System.Text.RegularExpressions;
using LiveKit.TestSupport;

namespace Livekit.Server.Sdk.Dotnet.Test
{
    // test-images/Dockerfile pins the container images of the integration tests of both test
    // projects. These tests keep a hand edit from bringing back a floating tag.
    public class TestImagesTest
    {
        [Fact]
        [Trait("Category", "Unit")]
        public void EveryImage_IsPinnedToAVersionTag()
        {
            Assert.NotEmpty(TestImages.All);
            Assert.All(TestImages.All, stage =>
            {
                // The tag follows the last ':' after the last '/' (a registry may have a port)
                var image = stage.Value.Split('@')[0];
                var name = image.Substring(image.LastIndexOf('/') + 1);
                var colon = name.IndexOf(':');
                Assert.True(colon > 0, $"Stage '{stage.Key}': {stage.Value} has no tag");
                var tag = name.Substring(colon + 1);
                Assert.Matches(new Regex(@"^v?\d+\.\d+"), tag);
            });
        }

        [Theory]
        [Trait("Category", "Unit")]
        [InlineData("livekit-server")]
        [InlineData("egress")]
        [InlineData("ingress")]
        [InlineData("sip")]
        [InlineData("livekit-cli")]
        [InlineData("redis")]
        [InlineData("nginx")]
        [InlineData("chrome")]
        public void StageUsedByAFixture_Exists(string stage)
        {
            Assert.NotEmpty(TestImages.Get(stage));
        }

        [Fact]
        [Trait("Category", "Unit")]
        public void Get_UnknownStage_NamesTheFileAndTheStage()
        {
            var e = Assert.Throws<InvalidOperationException>(() => TestImages.Get("no-such-stage"));
            Assert.Contains(TestImages.RelativePath, e.Message);
            Assert.Contains("no-such-stage", e.Message);
        }

        [Fact]
        [Trait("Category", "Unit")]
        public void Parse_ReadsNamedStages_AndSkipsCommentsAndBlankLines()
        {
            var stages = TestImages.Parse(
                new[]
                {
                    "# comment",
                    "",
                    "FROM redis:8.12.0 AS redis",
                    "from nginx:1.31.10-alpine as nginx",
                },
                "Dockerfile"
            );

            Assert.Equal(2, stages.Count);
            Assert.Equal("redis:8.12.0", stages["redis"]);
            Assert.Equal("nginx:1.31.10-alpine", stages["nginx"]);
        }

        [Theory]
        [Trait("Category", "Unit")]
        [InlineData("FROM redis:8.12.0")]
        [InlineData("RUN echo")]
        [InlineData("FROM redis:8.12.0 AS redis", "FROM redis:8.12.1 AS redis")]
        public void Parse_RejectsUnnamedStagesOtherInstructionsAndDuplicates(params string[] lines)
        {
            Assert.Throws<InvalidOperationException>(() => TestImages.Parse(lines, "Dockerfile"));
        }
    }
}
