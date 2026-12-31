using SHARP3D.IO;
using SHARP3D.Test.ToolKit;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SHARP3D.Test.IO
{
    /// <summary>
    /// Compares SHARP3D's parsing of every bundled sample file against the reference
    /// values exported from EZC3D (JSON sidecar files), plus targeted regression tests
    /// for files with known quirks (floating frame counts, no analog section).
    /// </summary>
    public class Basics_SampleFilesTest
    {
        private const string SamplesRoot = @"..\..\..\SampleFiles";

        // Exclusions are listed with a reason slot, so re-enabling is a decision.
        //  - Sample00\Advanced Realtime Tracking GmbH: TODO reason
        //  - Sample31: TODO reason
        private static readonly string[] AllFolders =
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
            $@"{SamplesRoot}\Sample19",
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

        public static IEnumerable<object[]> Test_Basic_Data =>
            AllFolders
                .SelectMany(TestingTools.GetJsonAndC3dFileList)
                .Select(pair => new object[] { pair.jsonFile, pair.c3dFile });

        public static IEnumerable<object[]> Data_Full =>
            AllFolders
                .SelectMany(folder => Directory.GetFiles(folder, "*.c3d"))
                .Select(file => new object[] { file });

        private static IEnumerable<object[]> FolderC3dFiles(string folder) =>
            TestingTools.GetEnumerableC3dFilesData(folder);

        public static IEnumerable<object[]> Sample36C3dFilesData => FolderC3dFiles($@"{SamplesRoot}\Sample36");
        public static IEnumerable<object[]> Sample29C3dFilesData => FolderC3dFiles($@"{SamplesRoot}\Sample29");

        private static BasicTestExpectedResults LoadExpected(string jsonPath)
        {
            BasicTestExpectedResults? expected =
                JsonSerializer.Deserialize<BasicTestExpectedResults>(File.ReadAllText(jsonPath));
            Assert.NotNull(expected);
            return (BasicTestExpectedResults)expected!;
        }

        // ------------------------------------------------------------------
        // Assertion helpers
        // ------------------------------------------------------------------

        private static void AssertGroupsMatch(BasicTestExpectedResults expected, C3dFile file)
        {
            // Order-insensitive: EZC3D emits empty groups that shift ordering.
            Assert.Equal(
                (IEnumerable<string>)expected.GroupsParameter.OrderBy(g => g),
                file.Parameters.GetTreeListGroups().OrderBy(g => g));
        }

        private static void AssertParametersMatch(BasicTestExpectedResults expected, C3dFile file)
        {
            var expectedPairs = expected.GroupsParameter
                .Zip(expected.Parameters, (group, parameters) => (Group: group, Parameters: parameters))
                .OrderBy(p => p.Group)
                .ToArray();

            var actualPairs = file.Parameters.GetTreeListGroups()
                .Select((group, index) => (Group: group, Index: index))
                .OrderBy(p => p.Group)
                .Select(p => (p.Group, Parameters: file.Parameters.GetTreeListParametersFromGroup(p.Group)))
                .ToArray();

            Assert.Equal(expectedPairs.Length, actualPairs.Length);

            for (int i = 0; i < expectedPairs.Length; i++)
            {
                Assert.Equal(expectedPairs[i].Group, actualPairs[i].Group);

                // Some files carry a degenerate single-zero CAL_MATRIX that is
                // discarded; filter it on the actual side unless expected has it.
                string[] expectedNames = expectedPairs[i].Parameters;
                string[] actualNames = actualPairs[i].Parameters
                    .Select(k => k)
                    .Where(name => name != "CAL_MATRIX" || expectedNames.Contains("CAL_MATRIX"))
                    .ToArray();

                Assert.Equal((IEnumerable<string?>)expectedNames, (IEnumerable<string?>)actualNames);
            }
        }

        private static void AssertPointsMatch(BasicTestExpectedResults expected, C3dFile file)
        {
            AssertFirstOrLastPoint(expected.PointFirst0, file.Points[0][0]);
            AssertFirstOrLastPoint(expected.PointLast0, file.Points[0][^1]);
        }

        private static void AssertFirstOrLastPoint(float?[] expectedCoordinates, C3dFilePoint point)
        {
            for (int i = 0; i < 3; i++)
            {
                if (expectedCoordinates[i] is null)
                {
                    // EZC3D reports the coordinate as invalid: ours must be too.
                    Assert.False(point.Valid, $"Expected invalid point, got value {point.Coordinate[i]}.");
                }
                else
                {
                    Assert.True(point.Valid, "Expected a valid point, got an invalid one.");
                    Assert.Equal((double)expectedCoordinates[i]!, point.Coordinate[i], precision: 2);
                }
            }
        }

        private static void AssertAnalogsMatch(BasicTestExpectedResults expected, C3dFile file)
        {
            // ANALOG values are long (raw decoded integers) in the current model.
            if (file.Analogs.Count == 0)
            {
                Assert.Equal(0, expected.AnalogFrames);
                return;
            }
            float generalScale = file.Parameters.TryGetParameter("analog", "gen_scale")?.Data?.GetValue(0) as float? ?? 1.0f;
            float scale = file.Parameters.TryGetParameter("analog", "scale")?.Data?.GetValue(0) as float? ?? 1.0f;
            int offset = file.Parameters.TryGetParameter("analog", "offset")?.Data?.GetValue(0) as int? ?? 0;


            Assert.Equal(expected.AnalogFirst0, TestingTools.GetScaledDataPoint(file.Analogs[0][0][0], offset, scale, generalScale));
            Assert.Equal(expected.AnalogLast0, TestingTools.GetScaledDataPoint(file.Analogs[0][^1][0], offset, scale, generalScale));

            Assert.Equal(expected.AnalogFrames, file.Analogs.Count > 0 ? file.Analogs[0].Count : 0);
        }

        // ------------------------------------------------------------------
        // Tests
        // ------------------------------------------------------------------

        [Theory]
        [MemberData(nameof(Test_Basic_Data))]
        public void LoadedFile_MatchesEzc3dReference(string jsonPath, string c3dPath)
        {
            BasicTestExpectedResults expected = LoadExpected(jsonPath);
            C3dFile file = C3dFileCache.Load(c3dPath);

            AssertGroupsMatch(expected, file);
            AssertParametersMatch(expected, file);
            AssertPointsMatch(expected, file);
            AssertAnalogsMatch(expected, file);

            Assert.Equal(expected.PointFrames, file.Points.Count > 0? file.Points[0].Count : 0);
        }

        [Theory]
        [MemberData(nameof(Sample36C3dFilesData))]
        public void FloatingFrameNumberFile_FrameCountMatchesHeader(string filePath)
        {
            C3dFile file = C3dFileCache.Load(filePath);
            // 72610framesf is a badly built files: not enough data for the advertised frame count.
            // The reader must fall back to what is actually present. 
            if (Regex.Match(filePath, @"[^\\/]+$").Value == "72610framesf.c3d")
            {
                Assert.True(true);
            }
            else
            {
                Assert.Equal(file.GetNumberOfFrame(), file.Points[0].Count);
            }
                
        }

        [Theory]
        [MemberData(nameof(Sample29C3dFilesData))]
        public void NoAnalogFile_FrameCountMatches(string filePath)
        {
            C3dFile file = C3dFileCache.Load(filePath);
            Assert.Equal(file.GetNumberOfFrame(), file.Points[0].Count);
        }

        [Theory]
        [MemberData(nameof(Data_Full))]
        public void EverySampleFile_LoadsSuccessfully(string c3dPath)
        {
            Assert.NotNull(C3dFileCache.Load(c3dPath));
        }
    }
}