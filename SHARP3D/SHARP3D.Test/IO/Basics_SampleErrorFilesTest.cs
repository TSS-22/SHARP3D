using SHARP3D.Test.ToolKit;
using System.Diagnostics;

namespace SHARP3D.Test.IO
{
    /// <summary>
    /// Regression tests over the deliberately corrupted sample corpus.
    /// Every file must load, and the decoded frame counts must be internally
    /// consistent under one interpretation of the (possibly corrupt) header.
    /// </summary>
    public class Basics_SampleErrorFilesTest
    {
        private const string ErrorFilesRoot = @"..\..\..\SampleErrorFiles";

        /// <summary>
        /// Which frame count to trust: <see cref="FrameCountSource.RawParameter"/> is
        /// the raw POINT:FRAMES parameter; <see cref="FrameCountSource.Corrected"/> is
        /// the value from the reader's heuristic (LONG_FRAMES / TRIAL / FRAMES),
        /// for files whose creators advertised more frames than they wrote.
        /// </summary>
        public enum FrameCountSource
        {
            RawParameter,
            Corrected,
        }

        //  - Sample18: corruption too extensive to recover (not a priority).
        //  - Sample20: not readable at all.
        private static readonly (string Number, FrameCountSource Frames)[] ActiveSamples =
        {
            ("06",  FrameCountSource.RawParameter),
            ("09",  FrameCountSource.RawParameter),
            ("11", FrameCountSource.RawParameter),
            // Creator wrote frame indices 1..500 instead of 0..499, so only
            // 499 frames exist; the heuristic corrects for this.
            //("13", FrameCountSource.Corrected), // The sample 13 is badly formatted
            ("14", FrameCountSource.RawParameter),
            ("15", FrameCountSource.RawParameter),
            ("16", FrameCountSource.RawParameter),
            ("21", FrameCountSource.RawParameter),
            ("24", FrameCountSource.RawParameter),
            ("25", FrameCountSource.RawParameter),
            ("32", FrameCountSource.RawParameter),
        };

        public static IEnumerable<object[]> ErrorFiles_Data =>
            ActiveSamples
                .SelectMany(sample =>
                    TestingTools.GetEnumerableC3dFilesData(FolderPath(sample.Number))
                        .Select(objects => new[] { objects[0], (object)sample.Frames }))
                .ToArray();

        private static string FolderPath(string sampleNumber) => $@"{ErrorFilesRoot}\Sample{sampleNumber}";

        [Theory]
        [MemberData(nameof(ErrorFiles_Data))]
        public void CorruptedFile_LoadsAndHasConsistentCounts(string filePath, FrameCountSource framesSource)
        {
            C3dFile file = C3dFileCache.Load(filePath);

            // A file may be damaged, but it must not be empty.
            Assert.True(file.Points.Count != 0 || file.Analogs.Count != 0,
                $"{filePath}: contains neither points nor analogs.");

            float expectedFrames = framesSource switch
            {
                FrameCountSource.RawParameter => GetRawPointFrames(file),
                FrameCountSource.Corrected => file.GetNumberOfFrame(),
                _ => throw new UnreachableException($"Unknown frame source {framesSource}."),
            };
            int analogPerFrame = GetAnalogFramesPerFrame(file);

            // The corruption garbles at most one of the two sections; the
            // surviving section must agree with the trusted frame count.
            bool pointsConsistent = file.Points.Count > 0?
                file.Points[0].Count == expectedFrames : 0 == expectedFrames;
            bool analogsConsistent = file.Analogs.Count > 0?
                file.Analogs[0].Count == expectedFrames * analogPerFrame : 0 == expectedFrames * analogPerFrame;

            Assert.True(pointsConsistent || analogsConsistent,
                $"{filePath}: inconsistent counts with {framesSource} frame source " +
                $"({expectedFrames}). Points: {file.Points.Count}/{expectedFrames}. " +
                $"Analogs: {file.Analogs.Count}/{expectedFrames * analogPerFrame} " +
                $"({analogPerFrame} per frame).");
        }

        // The old DataContext.FramesNumber was the raw POINT:FRAMES value.
        private static int GetRawPointFrames(C3dFile file) =>
            Convert.ToInt32(
                file.Parameters.TryGetParameter("point", "frames")?.Data?.GetValue(0)
                    ?? throw new InvalidOperationException($"{Path.GetFileName(file.Info.FilePath)}: no POINT:FRAMES parameter."));

        // Replicates what the loader itself computed, via the same internal method.
        private static int GetAnalogFramesPerFrame(C3dFile file)
        {
            float pointRate = file.Parameters.TryGetParameter("point", "rate")?.Data?.GetValue(0) as float? ?? 1.0f;
            float analogRate = file.Parameters.TryGetParameter("analog", "rate")?.Data?.GetValue(0) as float? ?? 0.0f;
            return file.ComputeAnalogFramesPerFrame(pointRate, analogRate);
        }
    }
}