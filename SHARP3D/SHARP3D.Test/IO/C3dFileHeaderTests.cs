using System.Collections.Concurrent;
using SHARP3D.Utils.Enum;

namespace SHARP3D.Test.Tests.BuilderTests.Header.TestSuite_01
{
    public class C3dFileHeaderTests
    {
        private const string SampleFolder = @"..\..\..\SampleFiles\Sample01";

        private static readonly string PathEb015pi = Path.Combine(SampleFolder, "Eb015pi.c3d");
        private static readonly string PathEb015pr = Path.Combine(SampleFolder, "Eb015pr.c3d");
        private static readonly string PathEb015si = Path.Combine(SampleFolder, "Eb015si.c3d");
        private static readonly string PathEb015sr = Path.Combine(SampleFolder, "Eb015sr.c3d");
        private static readonly string PathEb015vi = Path.Combine(SampleFolder, "Eb015vi.c3d");
        private static readonly string PathEb015vr = Path.Combine(SampleFolder, "Eb015vr.c3d");

        // Shared expectations: all six sample files carry the same header values.
        private const int ParameterSectionPointerValue = 512;  // header byte 3, decoded to bytes
        private const int DataSectionPointerValue = 5120; // header word 9, decoded to bytes
        private const int MarkersPerFrame = 26;   // word 3
        private const int AnalogSamplesPerFrame = 64;   // word 10 (see TODO on the test)
        private const float ScaleFactor = 0.0833333358f;  // words 7-8
        private const float Rate3dFrame = 50.0f;          // words 11-12
        private static readonly float[] EventTimes = { 2.720f, 5.400f, 7.320f };

        // One table feeds every theory: file path + its declared processor type.
        public static TheoryData<string, ProcessorType> Samples => new()
        {
            { PathEb015pi, ProcessorType.INTEL },
            { PathEb015pr, ProcessorType.INTEL },
            { PathEb015si, ProcessorType.SIG_MIPS },
            { PathEb015sr, ProcessorType.SIG_MIPS },
            { PathEb015vi, ProcessorType.DEC },
            { PathEb015vr, ProcessorType.DEC },
        };

        // Constructing a C3dFile decodes the whole data section; cache one instance
        // per path so ~60 theory rows don't re-parse the files.
        private static readonly ConcurrentDictionary<string, C3dFile> LoadedFiles = new();

        private static C3dFile Load(string path) => LoadedFiles.GetOrAdd(path, p => new C3dFile(p));

        // ---------------- guard ----------------

        [Theory]
        [MemberData(nameof(Samples))]
        public void SampleFiles_ExistOnDisk(string path, ProcessorType _)
            => Assert.True(File.Exists(path), $"Sample file missing: {path}");

        // ---------------- info ----------------

        [Theory]
        [MemberData(nameof(Samples))]
        public void Info_ProcessorFile_MatchesFile(string path, ProcessorType expected)
            => Assert.Equal(expected, Load(path).Info.ProcessorFile);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Info_FilePathAndLength_MatchFileSystem(string path, ProcessorType _)
        {
            C3dFile file = Load(path);
            Assert.EndsWith(Path.GetFileName(path), file.Info.FilePath);
            Assert.Equal(new FileInfo(path).Length, file.Info.FileLength);
        }

        // ---------------- header fields ----------------

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_PointerToParameterSection_MatchesSample(string path, ProcessorType _)
            => Assert.Equal(ParameterSectionPointerValue, Load(path).Header.PointerToParameterSection);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_PointerToDataSection_MatchesSample(string path, ProcessorType _)
            => Assert.Equal(DataSectionPointerValue, Load(path).Header.PointerToDataSection);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_StorageFormat_IsOriginal(string path, ProcessorType _)
            => Assert.Equal(StorageFormat.ORIGINAL, Load(path).Header.StorageFormat);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_MarkersPerFrame_MatchesSample(string path, ProcessorType _)
            => Assert.Equal(MarkersPerFrame, Load(path).Header.MarkersPerFrame);

        // TODO: value inconsistent between the hex dump and what Qualisys shows.
        // Kept as-is from the old suite so the discrepancy stays visible until resolved.
        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_AnalogFramePerDataFrame_MatchesSample(string path, ProcessorType _)
            => Assert.Equal(AnalogSamplesPerFrame, Load(path).Header.AnalogFramePerDataFrame);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_ScaleFactor_MatchesSample(string path, ProcessorType _)
            => Assert.Equal(ScaleFactor, Load(path).Header.ScaleFactor);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_Rate3dFrame_MatchesSample(string path, ProcessorType _)
            => Assert.Equal(Rate3dFrame, Load(path).Header.Rate3dFrame);

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_Events_TimesMatchSample(string path, ProcessorType _)
        {
            var events = Load(path).Header.Events;
            Assert.Equal(EventTimes.Length, events.Count);
            for (int i = 0; i < EventTimes.Length; i++)
            {
                Assert.Equal(EventTimes[i], events[i].EventTime);
            }
        }

        // ---------------- cross-consistency ----------------

        // Header pointers are block counts x 512 in C3D; the decoder exposes bytes.
        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_Pointers_AreBlockAligned(string path, ProcessorType _)
        {
            var header = Load(path).Header;
            Assert.Equal(0, header.PointerToParameterSection % 512);
            Assert.Equal(0, header.PointerToDataSection % 512);
        }

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_DataSection_ComesAfterParameterSection(string path, ProcessorType _)
            => Assert.True(
                Load(path).Header.PointerToDataSection > Load(path).Header.PointerToParameterSection,
                "Data section pointer must follow the parameter section.");

        [Theory]
        [MemberData(nameof(Samples))]
        public void Header_DataSection_WithinFile(string path, ProcessorType _)
        {
            C3dFile file = Load(path);
            Assert.True(file.Header.PointerToDataSection < file.Info.FileLength,
                "Data section pointer points past the end of the file.");
        }

        // ---------------- failure paths ----------------

        [Fact]
        public void C3dFile_MissingFile_ThrowsFileNotFoundException()
            => Assert.Throws<FileNotFoundException>(
                () => new C3dFile(Path.Combine(SampleFolder, "DoesNotExist.c3d")));
    }
}