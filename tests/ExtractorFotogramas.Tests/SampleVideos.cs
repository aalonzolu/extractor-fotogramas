using System;
using System.IO;
using Xunit;

namespace ExtractorFotogramas.Tests
{
    public sealed class SampleVideos : IDisposable
    {
        public const int ContainerFrameRate = 25;
        public const int ContainerSeconds = 3;
        public const int DvrFrameRate = 10;
        public const int DvrSeconds = 4;

        public SampleVideos()
        {
            Root = Path.Combine(Path.GetTempPath(), "extractor-pruebas-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(Root);
            Container = Generate("muestra.mp4", ContainerFrameRate, ContainerSeconds, "libx264", string.Empty);
            DvrH264 = Generate("dvr.h264", DvrFrameRate, DvrSeconds, "libx264", "-f h264 ");
            DvrHevc = Generate("dvr.h265", DvrFrameRate, DvrSeconds, "libx265", "-f hevc ");
        }

        public string Root { get; private set; }
        public string Container { get; private set; }
        public string DvrH264 { get; private set; }
        public string DvrHevc { get; private set; }

        public string NewDestination()
        {
            var destination = Path.Combine(Root, Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(destination);
            return destination;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(@"\\?\" + Root, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        string Generate(string fileName, int frameRate, int seconds, string encoder, string rawFormat)
        {
            var path = Path.Combine(Root, fileName);
            var run = Ffmpeg.Run(string.Format(
                "-hide_banner -nostdin -v error -y -f lavfi -i testsrc2=size=320x240:rate={0}:duration={1} "
                + "-c:v {2} -pix_fmt yuv420p {3}\"{4}\"",
                frameRate, seconds, encoder, rawFormat, path));
            if (run.ExitCode != 0 || !File.Exists(path))
            {
                throw new InvalidOperationException("No se pudo generar el video de prueba " + fileName + ".\n" + run.Messages);
            }
            return path;
        }
    }

    [CollectionDefinition(Name)]
    public sealed class SampleVideosCollection : ICollectionFixture<SampleVideos>
    {
        public const string Name = "Videos de muestra";
    }
}
