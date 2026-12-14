using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace ExtractorFotogramas.Tests
{
    public sealed class FfmpegRun
    {
        public int ExitCode { get; set; }
        public long ReportedFrames { get; set; }
        public int DecodingProblems { get; set; }
        public string Messages { get; set; }
    }

    public static class Ffmpeg
    {
        public const string BundledDirectoryVariable = "FFMPEG_DIR";

        public static string FfmpegPath
        {
            get { return Locate("ffmpeg"); }
        }

        public static string FfprobePath
        {
            get { return Locate("ffprobe"); }
        }

        public static FfmpegRun Run(string arguments)
        {
            long reportedFrames = 0;
            var decodingProblems = 0;
            var messages = new StringBuilder();
            var startInfo = new ProcessStartInfo(FfmpegPath, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (var process = new Process { StartInfo = startInfo })
            {
                process.OutputDataReceived += (sender, e) =>
                {
                    long frames;
                    if (e.Data != null && e.Data.StartsWith("frame=", StringComparison.Ordinal)
                        && long.TryParse(e.Data.Substring("frame=".Length).Trim(), out frames))
                    {
                        Interlocked.Exchange(ref reportedFrames, frames);
                    }
                };
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (string.IsNullOrEmpty(e.Data)) return;
                    if (FrameExtraction.IsDecodingProblem(e.Data)) Interlocked.Increment(ref decodingProblems);
                    lock (messages) messages.AppendLine(e.Data);
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                return new FfmpegRun
                {
                    ExitCode = process.ExitCode,
                    ReportedFrames = Interlocked.Read(ref reportedFrames),
                    DecodingProblems = decodingProblems,
                    Messages = "ffmpeg " + arguments + Environment.NewLine + messages,
                };
            }
        }

        static string Locate(string tool)
        {
            var bundledDirectory = Environment.GetEnvironmentVariable(BundledDirectoryVariable);
            var path = string.IsNullOrEmpty(bundledDirectory)
                ? FrameExtraction.LocateTool(tool, AppDomain.CurrentDomain.BaseDirectory)
                : Path.Combine(bundledDirectory, tool + ".exe");
            if (path == null || !File.Exists(path))
            {
                throw new FileNotFoundException(
                    "No se encontró " + tool + ". Indica la carpeta de FFmpeg en la variable " + BundledDirectoryVariable + ".", path ?? tool);
            }
            return path;
        }
    }
}
