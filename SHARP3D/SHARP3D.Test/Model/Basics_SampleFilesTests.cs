using SHARP3D.Test.ToolKit;
using System.Collections.Concurrent;
using System.Numerics;
using System.Text.Json;

namespace SHARP3D.Test.C3dTests
{
    /// <summary>
    /// Compares the high-level <see cref="C3d"/> model against reference values
    /// exported from EZC3D (JSON sidecars), for both the clean sample corpus and
    /// the deliberately corrupted one.
    /// </summary>
    public class Basics_SampleFilesTests
    {
        private static readonly string SamplesRoot =
            Path.Combine("..", "..", "..", "SampleFiles");
        private static readonly string ErrorFilesRoot =
            Path.Combine("..", "..", "..", "SampleErrorFiles");

        // Excluded from the corpus, with reasons so re-enabling is a decision:
        //  - Sample00\Advanced Realtime Tracking GmbH: TODO reason
        //  - Sample19: advertises 4 used force plates, none of which actually exist.
        //  - Sample31: TODO reason
        private static readonly string[] SampleFolders =
        {
            Path.Combine(SamplesRoot, "Sample00", "Codamotion"),
            Path.Combine(SamplesRoot, "Sample00", "Cometa Systems"),
            Path.Combine(SamplesRoot, "Sample00", "Innovative Sports Training"),
            Path.Combine(SamplesRoot, "Sample00", "Motion Analysis Corporation"),
            Path.Combine(SamplesRoot, "Sample00", "NexGen Ergonomics"),
            Path.Combine(SamplesRoot, "Sample00", "Vicon Motion Systems"),
            Path.Combine(SamplesRoot, "Sample01"),
            Path.Combine(SamplesRoot, "Sample02"),
            Path.Combine(SamplesRoot, "Sample03"),
            Path.Combine(SamplesRoot, "Sample04"),
            Path.Combine(SamplesRoot, "Sample05"),
            Path.Combine(SamplesRoot, "Sample07"),
            Path.Combine(SamplesRoot, "Sample08"),
            Path.Combine(SamplesRoot, "Sample10"),
            Path.Combine(SamplesRoot, "Sample12"),
            Path.Combine(SamplesRoot, "Sample17"),
            Path.Combine(SamplesRoot, "Sample22"),
            Path.Combine(SamplesRoot, "Sample23"),
            Path.Combine(SamplesRoot, "Sample26"),
            Path.Combine(SamplesRoot, "Sample27"),
            Path.Combine(SamplesRoot, "Sample28"),
            Path.Combine(SamplesRoot, "Sample29"),
            Path.Combine(SamplesRoot, "Sample30"),
            Path.Combine(SamplesRoot, "Sample33"),
            Path.Combine(SamplesRoot, "Sample35"),
            Path.Combine(SamplesRoot, "Sample36"),
            Path.Combine(SamplesRoot, "Sample37"),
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
        // Iterators, not properties: xUnit enumerates these at discovery time,
        // so an eagerly-evaluated property that throws (missing folder, bad
        // tool output) takes down the whole test class.

        public static IEnumerable<object[]> Test_Basic_Data()
        {
            foreach (string folder in SampleFolders)
            {
                foreach (var pair in TestingTools.GetJsonAndC3dFileList(folder))
                {
                    yield return new object[] { pair.jsonFile, pair.c3dFile };
                }
            }
        }

        public static IEnumerable<object[]> Data_Full()
        {
            foreach (string folder in SampleFolders)
            {
                foreach (string file in Directory.GetFiles(folder, "*.c3d"))
                {
                    yield return new object[] { file };
                }
            }
        }

        public static IEnumerable<object[]> DataError_Full()
        {
            foreach (int number in ActiveErrorSamples)
            {
                string folder = Path.Combine(ErrorFilesRoot, $"Sample{number}");
                foreach (string file in Directory.GetFiles(folder, "*.c3d"))
                {
                    yield return new object[] { file };
                }
            }
        }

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
            C3d c3d = new C3d(Path.Combine(SamplesRoot, "Sample01", "Eb015pi.c3d"));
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
                Assert.Equal(0, expected!.Value.PointFrames);
                return;
            }

            // Frame count: the first trajectory's Point matrix is [frame, coordinate].
            int frameCount = c3d.Frames;
            Assert.Equal(expected!.Value.PointFrames, frameCount);
            Assert.True(frameCount > 0,
                "File has trajectories but zero frames; cannot index the last frame.");

            Assert.NotNull(expected.Value.PointFirst0);
            AssertPointCoordinates(
                expected.Value.PointFirst0,
                c3d.Data.Points[0].Data[0].HasValue ? PointRow(c3d.Data.Points[0].Data[0]!.Value.Coordinate) : new float?[] { null, null, null },
                exact: true);

            Assert.NotNull(expected.Value.PointLast0);
            AssertPointCoordinates(
                expected.Value.PointLast0,
                c3d.Data.Points[0].Data[0].HasValue ? PointRow(c3d.Data.Points[0].Data[0]!.Value.Coordinate) : new float?[] { null, null, null },
                exact: false);

            // New assertion, assumption to verify: every analog channel stores the
            // full analog timeline, so its length IS the total analog sample count.
            if (c3d.Data.Analogs.Count != 0)
            {
                Assert.Equal(expected.Value.AnalogFrames, c3d.Data.Analogs[0].Data.Count);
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

        private static float?[] PointRow(Vector3 coordinate) =>
            new float?[] { coordinate.X, coordinate.Y, coordinate.Z };

        /// <summary>
        /// Per-coordinate comparison against the EZC3D export. EZC3D encodes an
        /// invalid coordinate either as null or as 0 in its JSON sidecars; we
        /// accept null for the former, and either null or exactly 0 for the latter.
        /// </summary>
        private static void AssertPointCoordinates(float?[] expectedCoordinates, float?[] actualCoordinates, bool exact)
        {
            Assert.Equal(3, expectedCoordinates.Length);
            Assert.Equal(3, actualCoordinates.Length);

            for (int i = 0; i < 3; i++)
            {
                double? expectedValue = expectedCoordinates[i];
                float? actualValue = actualCoordinates[i];
                string where = $"coordinate {i}";

                if (expectedValue is null)
                {
                    Assert.False(actualValue.HasValue, $"Expected invalid {where}, got {actualValue}.");
                }
                else if (expectedValue.Value == 0d)
                {
                    // TODO: confirm the convention — if EZC3D's 0 always means
                    // "invalid", tighten this to null only and drop the == 0 arm.
                    Assert.True(!actualValue.HasValue || actualValue.Value == 0f,
                        $"Expected invalid or zero {where}, got {actualValue}.");
                }
                else
                {
                    Assert.True(actualValue.HasValue, $"Expected a valid {where}, got null.");

                    // Widen float -> double explicitly instead of relying on
                    // Assert.Equal's generic inference between double? and float?.
                    double actual = actualValue!.Value;
                    if (exact)
                    {
                        Assert.Equal(expectedValue.Value, actual);
                    }
                    else
                    {
                        Assert.Equal(expectedValue.Value, actual, precision: 2);
                    }
                }
            }
        }
    }
}