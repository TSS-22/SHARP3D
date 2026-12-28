using SHARP3D.Test.ToolKit;
using System.Collections.Concurrent;
using System.Text.Json;

namespace SHARP3D.Test.C3dTests
{
    /// <summary>
    /// Compares the high-level <see cref="C3d"/> model against reference values
    /// exported from EZC3D (JSON sidecars), for both the clean sample corpus and
    /// the deliberately corrupted one.
    /// </summary>
    public class Basics
    {
        private const string SamplesRoot = @"..\..\..\SampleFiles";
        private const string ErrorFilesRoot = @"..\..\..\SampleErrorFiles";

        // Excluded from the corpus, with reasons so re-enabling is a decision:
        //  - Sample00\Advanced Realtime Tracking GmbH: TODO reason
        //  - Sample19: advertises 4 used force plates, none of which actually exist.
        //  - Sample31: TODO reason
        private static readonly string[] SampleFolders =
        {
            $@"{SamplesRoot}\Sample00\Codamotion",
            $@"{SamplesRoot}\Sample00\Cometa Systems",
            $@"{SamplesRoot}\Sample00\Innovative Sports Training",
            $@"{SamplesRoot}\Sample00\Motion Analysis Corporation",
            $@"{SamplesRoot}\Sample00\NexGen Ergonomics",
            $@"{SamplesRoot}\Sample00\Vicon Motion Systems",
            $@"{SamplesRoot}\Sample01",
            $@"{SamplesRoot}\Sample02",
            $@"{SamplesRoot}\Sample03",
            $@"{SamplesRoot}\Sample04",
            $@"{SamplesRoot}\Sample05",
            $@"{SamplesRoot}\Sample07",
            $@"{SamplesRoot}\Sample08",
            $@"{SamplesRoot}\Sample10",
            $@"{SamplesRoot}\Sample12",
            $@"{SamplesRoot}\Sample17",
            $@"{SamplesRoot}\Sample22",
            $@"{SamplesRoot}\Sample23",
            $@"{SamplesRoot}\Sample26",
            $@"{SamplesRoot}\Sample27",
            $@"{SamplesRoot}\Sample28",
            $@"{SamplesRoot}\Sample29",
            $@"{SamplesRoot}\Sample30",
            $@"{SamplesRoot}\Sample33",
            $@"{SamplesRoot}\Sample35",
            $@"{SamplesRoot}\Sample36",
            $@"{SamplesRoot}\Sample37",
        };

        // Error-corpus exclusions:
        //  - Sample13: creator wrote frame indices 1..500 instead of 0..499 and
        //    the axes are rotated (the dancing-on-the-floor file); needs
        //    dedicated handling before it can assert anything.
        //  - Sample18: corruption too extensive to recover. Not a priority.
        //  - Sample20: not readable at all.
        private static readonly int[] ActiveErrorSamples = { 6, 9, 11, 14, 15, 16, 21, 24, 25, 32 };

        // ------------------------------------------------------------------
        // Data sources
        // ------------------------------------------------------------------

        public static IEnumerable<object[]> Test_Basic_Data =>
            SampleFolders
                .SelectMany(TestingTools.GetJsonAndC3dFileList)
                .Select(pair => new object[] { pair.jsonFile, pair.c3dFile });

        public static IEnumerable<object[]> Data_Full =>
            SampleFolders
                .SelectMany(folder => Directory.GetFiles(folder, "*.c3d"))
                .Select(file => new object[] { file });

        public static IEnumerable<object[]> DataError_Full =>
            ActiveErrorSamples
                .SelectMany(number => Directory.GetFiles($@"{ErrorFilesRoot}\Sample{number}", "*.c3d"))
                .Select(file => new object[] { file });

        // ------------------------------------------------------------------
        // Loading (cached: each file is parsed once per test run; the C3d
        // constructor decodes the whole file and runs parameter cleanup)
        // ------------------------------------------------------------------

        private static readonly ConcurrentDictionary<string, C3d> LoadedFiles = new();

        private static C3d LoadC3d(string path) =>
            LoadedFiles.GetOrAdd(Path.GetFullPath(path), p => new C3d(p));

        // ------------------------------------------------------------------
        // Tests
        // ------------------------------------------------------------------

        [Fact]
        public void C3d_FromSampleFile_Constructs()
        {
            C3d c3d = new C3d(@"..\..\..\SampleFiles\Sample01\Eb015pi.c3d");
            Assert.NotNull(c3d);
        }

        [Fact]
        public void C3d_EmptyConstructor_Constructs()
        {
            C3d c3d = new C3d();
            Assert.NotNull(c3d);
        }

        [Theory]
        [MemberData(nameof(Test_Basic_Data))]
        public void LoadedFile_FirstLastPointAndFrameCountMatchEzc3d(string jsonPath, string c3dPath)
        {
            BasicTestExpectedResults? expected =
                JsonSerializer.Deserialize<BasicTestExpectedResults>(File.ReadAllText(jsonPath));
            Assert.NotNull(expected);

            C3d c3d = LoadC3d(c3dPath);

            if (c3d.Data.Points.Count == 0)
            {
                Assert.Equal(0, expected!.PointFrames);
                return;
            }

            // Frame count: the first trajectory's Point matrix is [frame, coordinate].
            int frameCount = c3d.Data.Points[0].Point.GetLength(0);
            Assert.Equal(expected!.PointFrames, frameCount);

            AssertPointCoordinates(expected.PointFirst0, PointRow(c3d.Data.Points[0].Point, 0), exact: true);
            AssertPointCoordinates(expected.PointLast0, PointRow(c3d.Data.Points[0].Point, frameCount - 1), exact: false);

            // New assertion, assumption to verify: every analog channel stores the
            // full analog timeline, so its length IS the total analog sample count.
            if (c3d.Data.Analogs.Count != 0)
            {
                Assert.Equal(expected.AnalogFrames, c3d.Data.Analogs[0].Data.Count);
            }
        }

        [Theory]
        [MemberData(nameof(Data_Full))]
        public void EverySampleFile_LoadsSuccessfully(string c3dPath)
            => Assert.NotNull(LoadC3d(c3dPath));

        [Theory]
        [MemberData(nameof(DataError_Full))]
        public void EveryCorruptedSampleFile_LoadsSuccessfully(string c3dPath)
            => Assert.NotNull(LoadC3d(c3dPath));

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static float?[] PointRow(float?[,] point, int frame) =>
            new[] { point[frame, 0], point[frame, 1], point[frame, 2] };

        /// <summary>
        /// Per-coordinate comparison against the EZC3D export. EZC3D encodes an
        /// invalid coordinate either as null or as 0 in its JSON sidecars; we
        /// accept null for the former, and either null or exactly 0 for the latter.
        /// </summary>
        private static void AssertPointCoordinates(double?[] expectedCoordinates, float?[] actualCoordinates, bool exact)
        {
            for (int i = 0; i < 3; i++)
            {
                double? expectedValue = expectedCoordinates[i];
                float? actualValue = actualCoordinates[i];
                string where = $"coordinate {i}";

                if (expectedValue is null)
                {
                    Assert.False(actualValue.HasValue, $"Expected invalid {where}, got {actualValue}.");
                }
                else if (expectedValue == 0)
                {
                    // TODO: confirm the convention — if EZC3D's 0 always means
                    // "invalid", tighten this to null only and drop the == 0 arm.
                    Assert.True(!actualValue.HasValue || actualValue == 0f,
                        $"Expected invalid or zero {where}, got {actualValue}.");
                }
                else
                {
                    Assert.True(actualValue.HasValue, $"Expected a valid {where}, got null.");
                    if (exact)
                    {
                        Assert.Equal(expectedValue, actualValue);
                    }
                    else
                    {
                        Assert.Equal((double)actualValue!.Value, expectedValue.Value, precision: 2);
                    }
                }
            }
        }
    }
}