using SHARP3D.Model;
using SHARP3D.Model.Data;
using SHARP3D.Model.Parameter;
using System.Collections.Concurrent;

namespace SHARP3D.Test.C3dTests
{
    /// <summary>
    /// Save/round-trip tests: every sample file (clean and corrupted corpora) must
    /// encode back to disk, reload, and preserve the parsed model's content.
    /// </summary>
    public class Save
    {
        private const string SamplesRoot = @"..\..\..\SampleFiles";
        private const string ErrorFilesRoot = @"..\..\..\SampleErrorFiles";

        // Exclusions, with reasons so re-enabling is a decision:
        //  - Sample00\Advanced Realtime Tracking GmbH: TODO reason
        //  - Sample19: advertises 4 used force plates, none of which actually exist.
        //  - Sample31, Sample34: TODO reason
        // Error corpus:
        //  - Sample13: frame indices written 1..500 instead of 0..499 + rotated axes.
        //  - Sample18: corruption too extensive to recover. Not a priority.
        //  - Sample20: not readable at all.
        private static readonly string[] SampleFolders =
        {
            $@"{SamplesRoot}\Sample00\Codamotion",
            $@"{SamplesRoot}\Sample00\Cometa Systems",
            $@"{SamplesRoot}\Sample00\Innovative Sports Training",
            $@"{SamplesRoot}\Sample00\Motion Analysis Corporation",
            $@"{SamplesRoot}\Sample00\NexGen Ergonomics",
            $@"{SamplesRoot}\Sample00\Vicon Motion Systems",
            $@"{SamplesRoot}\Sample01", $@"{SamplesRoot}\Sample02",
            $@"{SamplesRoot}\Sample03", $@"{SamplesRoot}\Sample04",
            $@"{SamplesRoot}\Sample05", $@"{SamplesRoot}\Sample07",
            $@"{SamplesRoot}\Sample08", $@"{SamplesRoot}\Sample10",
            $@"{SamplesRoot}\Sample12", $@"{SamplesRoot}\Sample17",
            $@"{SamplesRoot}\Sample22", $@"{SamplesRoot}\Sample23",
            $@"{SamplesRoot}\Sample26", $@"{SamplesRoot}\Sample27",
            $@"{SamplesRoot}\Sample28", $@"{SamplesRoot}\Sample29",
            $@"{SamplesRoot}\Sample30", $@"{SamplesRoot}\Sample33",
            $@"{SamplesRoot}\Sample35", $@"{SamplesRoot}\Sample36",
            $@"{SamplesRoot}\Sample37",
        };

        private static readonly int[] ActiveErrorSamples = { 6, 9, 11, 14, 15, 16, 21, 24, 25, 32 };

        public static IEnumerable<object[]> Data_Full =>
            SampleFolders
                .SelectMany(folder => Directory.GetFiles(folder, "*.c3d"))
                .Select(file => new object[] { file });

        public static IEnumerable<object[]> DataError_Full =>
            ActiveErrorSamples
                .SelectMany(n => Directory.GetFiles($@"{ErrorFilesRoot}\Sample{n}", "*.c3d"))
                .Select(file => new object[] { file });

        // ------------------------------------------------------------------
        // Round-trip plumbing
        // ------------------------------------------------------------------

        private static readonly ConcurrentDictionary<string, C3d> LoadedFiles = new();

        private static C3d LoadC3d(string path) =>
            LoadedFiles.GetOrAdd(Path.GetFullPath(path), p => new C3d(p));

        /// <summary>
        /// Saves a parsed model to a unique file in the system temp directory
        /// (never inside the sample corpus) and reloads it. The saved file is
        /// deleted whether or not the reload succeeds.
        /// </summary>
        private static (C3d Original, C3d Reloaded, string SavedPath) RoundTrip(string c3dPath)
        {
            C3d original = LoadC3d(c3dPath);

            string tempDir = Path.Combine(Path.GetTempPath(), "SHARP3D_test_saves");
            Directory.CreateDirectory(tempDir);
            string fileName = $"{Path.GetFileNameWithoutExtension(c3dPath)}_{Guid.NewGuid():N}";

            // NOTE: relies on Save(filePath, fileName) producing filePath/fileName.c3d.
            string savedPath = Path.Combine(tempDir, $"{fileName}.c3d");
            original.Save(tempDir, fileName);

            try
            {
                return (original, new C3d(savedPath), savedPath);
            }
            finally
            {
                File.Delete(savedPath);
            }
        }

        // ------------------------------------------------------------------
        // Tests
        // ------------------------------------------------------------------

        [Theory]
        [MemberData(nameof(Data_Full))]
        public void SavedFile_IsCreatedAndReloadable(string c3dPath)
        {
            C3d original = LoadC3d(c3dPath);
            (_, _, _) = RoundTrip(c3dPath);   // constructor throws if the file is unreadable
            Assert.NotNull(original);
        }

        [Theory]
        [MemberData(nameof(Data_Full))]
        public void SavedFile_ReloadsThroughC3dFileDecoder(string c3dPath)
        {
            LoadC3d(c3dPath);
            (_, _, string savedPath) = RoundTrip(c3dPath);

            // Decoder-level reload: the written bytes must be a valid C3D file.
            var decoded = new C3dFile(savedPath);
            Assert.NotNull(decoded);
        }

        [Theory]
        [MemberData(nameof(Data_Full))]
        public void SavedFile_ReloadsThroughC3dModel(string c3dPath)
        {
            (_, C3d reloaded, _) = RoundTrip(c3dPath);
            Assert.NotNull(reloaded);
        }

        [Theory]
        [MemberData(nameof(Data_Full))]
        public void SavedFile_PreservesModelContent(string c3dPath)
        {
            (C3d original, C3d reloaded, _) = RoundTrip(c3dPath);
            AssertModelsEquivalent(original, reloaded, c3dPath);
        }

        // Error corpus: saving must not throw and the result must be re-readable.
        // Deep-content comparison is intentionally NOT applied here: the models are
        // built from corrupted files, so the round-trip only has to be stable.
        [Theory]
        [MemberData(nameof(DataError_Full))]
        public void CorruptedFile_RoundTripsWithoutThrowing(string c3dPath)
        {
            (_, C3d reloaded, _) = RoundTrip(c3dPath);
            Assert.NotNull(reloaded);
        }

        // ------------------------------------------------------------------
        // Model comparison
        // ------------------------------------------------------------------

        private static void AssertModelsEquivalent(C3d file1, C3d file2, string origin)
        {
            // Required values, now public fields on C3d (was Required.Point/Analog).
            Assert.Equal(file1.Frames, file2.Frames);
            Assert.Equal(file1.Rate, file2.Rate);
            Assert.Equal(file1.MaximumInterpolationGap, file2.MaximumInterpolationGap);
            Assert.Equal(file1.AnalogFramePerFrame, file2.AnalogFramePerFrame);
            // NOTE: FilePath deliberately not compared (the reload has a different path),
            // and the old Units/GeneralScale top-level checks have no equivalent anymore —
            // GeneralScale is compared per channel below. If Units still matters, it lives
            // in the POINT:UNITS parameter, covered by the parameter comparison.

            // Trajectories
            Assert.Equal(file1.Data.Points.Count, file2.Data.Points.Count);
            for (int idTraj = 0; idTraj < file1.Data.Points.Count; idTraj++)
            {
                C3dTrajectory traj1 = file1.Data.Points[idTraj];
                C3dTrajectory traj2 = file2.Data.Points[idTraj];

                Assert.Equal(traj1.Label, traj2.Label);
                Assert.Equal(traj1.Data.Count, traj2.Data.Count);

                // The old CameraMask/Residual asserts are gone: the current
                // trajectory model stores HasValue + Coordinate per sample.
                // Quantisation through the int16-encoded scale factor makes the
                // round-trip lossy, hence the tolerance from GetScaleFactor.
                float coordinateTolerance = Math.Abs(file1.GetScaleFactor()) / 2f * 1.01f;

                for (int idPoint = 0; idPoint < traj1.Data.Count; idPoint++)
                {
                    Assert.Equal(traj1.Data[idPoint].HasValue, traj2.Data[idPoint].HasValue);
                    if (traj1.Data[idPoint].HasValue)
                    {
                        var c1 = traj1.Data[idPoint]!.Value.Coordinate;
                        var c2 = traj2.Data[idPoint]!.Value.Coordinate;
                        AssertFloatEqual(c1.X, c2.X, coordinateTolerance, $"trajectory {traj1.Label} frame {idPoint} X");
                        AssertFloatEqual(c1.Y, c2.Y, coordinateTolerance, $"trajectory {traj1.Label} frame {idPoint} Y");
                        AssertFloatEqual(c1.Z, c2.Z, coordinateTolerance, $"trajectory {traj1.Label} frame {idPoint} Z");
                    }
                }
            }

            // Stand-alone analog channels
            Assert.Equal(file1.Data.Analogs.Count, file2.Data.Analogs.Count);
            for (int idChannel = 0; idChannel < file1.Data.Analogs.Count; idChannel++)
            {
                AssertAnalogChannelEquivalent(
                    file1.Data.Analogs[idChannel], file2.Data.Analogs[idChannel],
                    $"analog channel {idChannel}");
            }

            // Forceplates
            Assert.Equal(file1.Data.Forceplates.Count, file2.Data.Forceplates.Count);
            for (int idFp = 0; idFp < file1.Data.Forceplates.Count; idFp++)
            {
                C3dForceplate fp1 = file1.Data.Forceplates[idFp];
                C3dForceplate fp2 = file2.Data.Forceplates[idFp];

                // ASSUMED still on the model (present in the forceplate parameter
                // encoder you built); remove any line whose property was dropped.
                Assert.Equal(fp1.Type, fp2.Type);
                Assert.Equal(fp1.Zero, fp2.Zero);
                Assert.Equal(fp1.Corners, fp2.Corners);
                Assert.Equal(fp1.Origin, fp2.Origin);

                Assert.Equal(fp1.Channels.Count, fp2.Channels.Count);
                for (int idChannel = 0; idChannel < fp1.Channels.Count; idChannel++)
                {
                    AssertAnalogChannelEquivalent(
                        fp1.Channels[idChannel], fp2.Channels[idChannel],
                        $"forceplate {idFp} channel {idChannel}");
                }
            }

            // Header events (counts compared, so a dropped event fails loudly)
            Assert.Equal(file1.Events.HeaderEvents.Count, file2.Events.HeaderEvents.Count);
            for (int i = 0; i < file1.Events.HeaderEvents.Count; i++)
            {
                Assert.Equal(file1.Events.HeaderEvents[i], file2.Events.HeaderEvents[i]);
            }

            AssertParametersEquivalent(file1, file2);
        }

        private static void AssertAnalogChannelEquivalent(C3dAnalogChannel ch1, C3dAnalogChannel ch2, string where)
        {
            Assert.Equal(ch1.Label, ch2.Label);
            Assert.Equal(ch1.Bits, ch2.Bits);
            AssertFloatEqual(ch1.Scale, ch2.Scale, 1e-6f, $"{where} scale");
            AssertFloatEqual(ch1.Offset, ch2.Offset, 1e-4f, $"{where} offset");
            AssertFloatEqual(ch1.Rate, ch2.Rate, 1e-4f, $"{where} rate");
            Assert.Equal(ch1.Units, ch2.Units);
            AssertFloatEqual(ch1.GeneralScale, ch2.GeneralScale, 1e-6f, $"{where} general scale");

            // Physical values: round-trip through int16 introduces at most half
            // a quantisation step of error. Tolerance to tune once you see the
            // real magnitude on your corpus (fixed 1e-3 as a starting point).
            Assert.Equal(ch1.Data.Count(), ch2.Data.Count());
            float tolerance = 1e-3f;
            for (int i = 0; i < ch1.Data.Count(); i++)
            {
                AssertFloatEqual(ch1.Data.ElementAt(i), ch2.Data.ElementAt(i), tolerance, $"{where} sample {i}");
            }
        }

        private static void AssertFloatEqual(float expected, float actual, float tolerance, string what)
            => Assert.True(
                MathF.Abs(expected - actual) <= tolerance,
                $"{what}: expected {expected}, got {actual} (tolerance {tolerance}).");

        private static void AssertParametersEquivalent(C3d file1, C3d file2)
        {
            // No TRIAL exclusion here, unlike the old test: the C3d constructor
            // already deletes managed parameters, so both sides hold the same
            // non-managed set by construction. If your encoder re-emits managed
            // parameters under a different policy, restore the filter.
            string[] groups1 = file1.Parameters.GetTreeListGroups()
                .OrderBy(g => g, StringComparer.Ordinal)
                .ToArray();
            string[] groups2 = file2.Parameters.GetTreeListGroups()
                .OrderBy(g => g, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(groups1, groups2);

            foreach (string groupName in groups1)
            {
                C3dParameterGroup group1 = file1.Parameters.GetGroup(groupName);
                C3dParameterGroup group2 = file2.Parameters.GetGroup(groupName);

                var sorted1 = group1.Parameters.OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
                var sorted2 = group2.Parameters.OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();

                Assert.Equal(sorted1.Length, sorted2.Length);

                for (int i = 0; i < sorted1.Length; i++)
                {
                    Assert.Equal(sorted1[i].Name, sorted2[i].Name);
                    Assert.Equal(sorted1[i].Dimensions, sorted2[i].Dimensions);
                    // Actual point-by-point data comparison (the original compared
                    // group1 with itself, so this could never fail).
                    Assert.True(
                        sorted1[i].Data.Cast<object>().SequenceEqual(sorted2[i].Data.Cast<object>()),
                        $"Parameter {groupName}:{sorted1[i].Name} data differs after round-trip.");
                }
            }
        }
    }
}