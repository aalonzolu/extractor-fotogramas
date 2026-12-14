using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace ExtractorFotogramas.Tests
{
    [Collection(SampleVideosCollection.Name)]
    public sealed class ExtractionTests
    {
        const int WindowsPathLimit = 260;

        readonly SampleVideos samples;

        public ExtractionTests(SampleVideos samples)
        {
            this.samples = samples;
        }

        [Fact]
        public void ProbesContainerVideo()
        {
            var video = FrameExtraction.ProbeVideo(Ffmpeg.FfprobePath, samples.Container);

            Assert.False(video.IsRawStream);
            Assert.Equal(320, video.Width);
            Assert.Equal(240, video.Height);
            Assert.Equal(SampleVideos.ContainerFrameRate, video.FramesPerSecond);
            Assert.InRange(video.DurationSeconds, SampleVideos.ContainerSeconds - 0.05, SampleVideos.ContainerSeconds + 0.05);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(2, 2)]
        [InlineData(0, 1)]
        public void ExtractsEveryFrameOfEachRequestedSecond(double start, double end)
        {
            var extraction = Extract(samples.Container, new[] { new TimeRange(start, end) });

            var expectedFrames = (int)(end - start + 1) * SampleVideos.ContainerFrameRate;
            Assert.Equal(expectedFrames, extraction.Frames.Count);
            Assert.Equal(expectedFrames, extraction.Run.ReportedFrames);
        }

        [Fact]
        public void ExtractsWholeVideo()
        {
            var extraction = Extract(samples.Container, null);

            Assert.Equal(SampleVideos.ContainerFrameRate * SampleVideos.ContainerSeconds, extraction.Frames.Count);
        }

        [Fact]
        public void NamesFramesAfterTheUntouchedVideoName()
        {
            var extraction = Extract(samples.Container, new[] { new TimeRange(1, 1) });

            var digits = FrameExtraction.PaddingFor(extraction.Video).Digits;
            var pattern = new Regex("^" + Regex.Escape(Path.GetFileName(samples.Container)) + "_\\d{" + digits + ",}\\.png$");
            Assert.All(extraction.Frames, frame => Assert.Matches(pattern, Path.GetFileName(frame)));
        }

        [Theory]
        [InlineData("h264")]
        [InlineData("hevc")]
        public void ExtractsRawDvrStreamAtTheFrameRateGivenByTheUser(string format)
        {
            var path = format == "h264" ? samples.DvrH264 : samples.DvrHevc;
            var video = FrameExtraction.ProbeVideo(Ffmpeg.FfprobePath, path);

            Assert.True(video.IsRawStream);
            Assert.Equal(format, video.FormatName);
            Assert.Equal(SampleVideos.DvrFrameRate * SampleVideos.DvrSeconds, video.PacketCount);

            video.AssumedFrameRate = SampleVideos.DvrFrameRate;
            Assert.Equal(SampleVideos.DvrSeconds, video.DurationSeconds);

            var extraction = Extract(path, video, new[] { new TimeRange(2, 2) }, samples.NewDestination());
            Assert.Equal(SampleVideos.DvrFrameRate, extraction.Frames.Count);
        }

        [Fact]
        public void HashReportMatchesIndependentlyComputedHashes()
        {
            var extraction = Extract(samples.Container, new[] { new TimeRange(1, 1) });
            var reportPath = WriteReport(extraction);

            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(reportPath).Take(3));
            var report = File.ReadAllLines(reportPath, Encoding.UTF8);
            Assert.Contains("SHA-256 del Video Original: " + Hex(SHA256.Create(), samples.Container), report);
            Assert.Contains("SHA-512 del Video Original: " + Hex(SHA512.Create(), samples.Container), report);
            Assert.Contains("Fotogramas Extraídos: " + extraction.Frames.Count, report);
            Assert.DoesNotContain(report, line => line.StartsWith("ADVERTENCIA", StringComparison.Ordinal));
            foreach (var frame in extraction.Frames)
            {
                Assert.Contains(Path.GetFileName(frame) + "  :  " + Hex(SHA256.Create(), frame), report);
                Assert.Contains(Path.GetFileName(frame) + "  :  " + Hex(SHA512.Create(), frame), report);
            }
        }

        [Fact]
        public void WorksWithPathsLongerThanTheWindowsLimit()
        {
            var directory = samples.NewDestination();
            while (directory.Length < WindowsPathLimit + 20)
            {
                directory = Path.Combine(directory, "carpeta de evidencia con un nombre largo");
                LongPathFileSystem.CreateDirectory(directory);
            }
            var videoPath = Path.Combine(directory, "video de la camara exportado del DVR sin renombrar.mp4");
            CopyToLongPath(samples.Container, videoPath);

            var video = FrameExtraction.ProbeVideo(Ffmpeg.FfprobePath, videoPath);
            Assert.Equal(320, video.Width);

            var extraction = Extract(videoPath, video, new[] { new TimeRange(0, 0) }, directory);
            Assert.Equal(SampleVideos.ContainerFrameRate, extraction.Frames.Count);
            Assert.All(extraction.Frames, frame => Assert.True(frame.Length > WindowsPathLimit, frame));
            Assert.True(LongPathFileSystem.FileExists(WriteReport(extraction)));
        }

        Extraction Extract(string videoPath, IList<TimeRange> ranges)
        {
            var video = FrameExtraction.ProbeVideo(Ffmpeg.FfprobePath, videoPath);
            return Extract(videoPath, video, ranges, samples.NewDestination());
        }

        static Extraction Extract(string videoPath, VideoInfo video, IList<TimeRange> ranges, string destination)
        {
            var outputDirectory = FrameExtraction.OutputDirectoryFor(LongPathFileSystem.WithSeparator(destination), videoPath, DateTime.Now);
            LongPathFileSystem.CreateDirectory(outputDirectory);
            var padding = FrameExtraction.PaddingFor(video);
            var arguments = FrameExtraction.FfmpegArguments(videoPath, ranges, video.InputFrameRate, outputDirectory, padding.Digits);
            var run = Ffmpeg.Run(arguments);
            Assert.True(run.ExitCode == 0, run.Messages);
            return new Extraction
            {
                VideoPath = videoPath,
                Video = video,
                Directory = outputDirectory,
                Arguments = arguments,
                Run = run,
                Frames = FrameExtraction.ExtractedFrames(outputDirectory),
            };
        }

        static string WriteReport(Extraction extraction)
        {
            var header = new ReportHeader
            {
                Generator = "Pruebas automáticas",
                VideoPath = extraction.VideoPath,
                VideoHashes = FrameExtraction.ComputeHashes(extraction.VideoPath),
                VideoFormat = FrameExtraction.DescribeVideoFormat(extraction.Video),
                Timestamp = DateTime.Now,
                Selection = "prueba",
                FfmpegVersion = FrameExtraction.FfmpegVersion(Ffmpeg.FfmpegPath),
                FfmpegArguments = extraction.Arguments,
                ReportedFrames = (int)extraction.Run.ReportedFrames,
            };
            return FrameExtraction.WriteHashReport(extraction.Directory, header, (done, total) => { });
        }

        static void CopyToLongPath(string source, string destination)
        {
            using (var input = File.OpenRead(source))
            using (var output = LongPathFileSystem.CreateNewForWriting(destination))
            {
                input.CopyTo(output);
            }
        }

        static string Hex(HashAlgorithm algorithm, string path)
        {
            using (algorithm)
            {
                return string.Concat(algorithm.ComputeHash(File.ReadAllBytes(path)).Select(b => b.ToString("x2")));
            }
        }

        sealed class Extraction
        {
            public string VideoPath { get; set; }
            public VideoInfo Video { get; set; }
            public string Directory { get; set; }
            public string Arguments { get; set; }
            public FfmpegRun Run { get; set; }
            public IList<string> Frames { get; set; }
        }
    }
}
