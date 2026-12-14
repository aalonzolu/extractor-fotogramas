using Xunit;

namespace ExtractorFotogramas.Tests
{
    public sealed class TimeAndPaddingTests
    {
        [Theory]
        [InlineData(0, "00:00:00")]
        [InlineData(65, "00:01:05")]
        [InlineData(3725, "01:02:05")]
        [InlineData(65.5, "00:01:05.5")]
        public void FormatsTimesLikeThePlayer(double seconds, string expected)
        {
            Assert.Equal(expected, FrameExtraction.FormatPlaybackTime(seconds));
        }

        [Fact]
        public void SelectsEachSecondFromItsStartUntilBeforeTheNext()
        {
            var expression = FrameExtraction.BuildSelectExpression(new[] { new TimeRange(5, 5), new TimeRange(10, 12) });

            Assert.Equal("gte(t,5)*lt(t,6)+gte(t,10)*lt(t,13)", expression);
        }

        [Theory]
        [InlineData("3.000000", "25/1", 75, 2)]
        [InlineData("3600.5", "30000/1001", 3600 * 29, 6)]
        [InlineData("", "", 9000, 4)]
        public void EstimatesFramesAndPaddingFromDurationAndFrameRate(string duration, string frameRate, long frames, int digits)
        {
            var padding = FrameExtraction.EstimatePadding(duration, frameRate);

            Assert.Equal(frames, padding.EstimatedFrames);
            Assert.Equal(digits, padding.Digits);
        }

        [Theory]
        [InlineData("[h264 @ 0000020] Invalid NAL unit size (1234 > 567).", true)]
        [InlineData("[h264 @ 0000020] concealing 120 DC, 120 AC, 120 MV errors in P frame", true)]
        [InlineData("Stream mapping:", false)]
        public void RecognizesDecodingProblems(string message, bool isProblem)
        {
            Assert.Equal(isProblem, FrameExtraction.IsDecodingProblem(message));
        }
    }
}
