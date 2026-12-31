using SHARP3D.Exceptions;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;

namespace SHARP3D.Test.Utils
{
    public class C3dBytesConvertorTests
    {
        // ------------------------------------------------------------------
        // Fixtures
        //
        // 16-bit integers: DEC and Intel are both little-endian for INT16 in
        // C3D files, so the same bytes decode the same way. Only floats differ.
        // ------------------------------------------------------------------

        private static readonly byte[] TestBytesInt_LittleEndian = { 0xC2, 0x01 };          // 450
        private static readonly byte[] TestBytesInt_BigEndian = { 0x01, 0xC2 };          // 450

        private static readonly byte[] TestBytesFloat_INTEL = { 0x00, 0x00, 0x48, 0x42 };  // 50.0f, IEEE little-endian
        private static readonly byte[] TestBytesFloat_SIGMIPS = { 0x42, 0x48, 0x00, 0x00 }; // 50.0f, IEEE big-endian
        private static readonly byte[] TestBytesFloat_DEC = { 0x48, 0x43, 0x00, 0x00 }; // 50.0f, DEC F-floating
                                                                                        // (word order + exponent format)

        // ------------------------------------------------------------------
        // ToInt — explicit byte patterns (pins the on-disk encoding)
        // ------------------------------------------------------------------

        public static TheoryData<int, byte[], ProcessorType> ToInt_BytePatterns => new()
        {
            // Little-endian (Intel, and DEC for integers)
            { 450,  TestBytesInt_LittleEndian, ProcessorType.INTEL },
            { 450,  TestBytesInt_LittleEndian, ProcessorType.DEC },
            { 0,    new byte[] { 0x00, 0x00 }, ProcessorType.INTEL },
            { 1,    new byte[] { 0x01, 0x00 }, ProcessorType.INTEL },
            { -1,   new byte[] { 0xFF, 0xFF }, ProcessorType.INTEL },
            { -2,   new byte[] { 0xFE, 0xFF }, ProcessorType.INTEL },
            { 32767,  new byte[] { 0xFF, 0x7F }, ProcessorType.INTEL },   // short.MaxValue
            { -32768, new byte[] { 0x00, 0x80 }, ProcessorType.INTEL },   // short.MinValue
            { -450, new byte[] { 0x3E, 0xFE }, ProcessorType.INTEL },     // sign extension under little-endian

            // Big-endian (SIG MIPS)
            { 450,  TestBytesInt_BigEndian,    ProcessorType.SIG_MIPS },
            { -450, new byte[] { 0xFE, 0x3E }, ProcessorType.SIG_MIPS },
            { -1,   new byte[] { 0xFF, 0xFF }, ProcessorType.SIG_MIPS },
        };

        [Theory]
        [MemberData(nameof(ToInt_BytePatterns))]
        public void ToInt_ReturnsExpectedValue(int expected, byte[] bytes, ProcessorType processor)
            => Assert.Equal(expected, C3dBytesConvertor.ToInt(bytes, processor));

        // ------------------------------------------------------------------
        // ToBytes — explicit byte patterns
        // ------------------------------------------------------------------

        public static TheoryData<byte[], int, ProcessorType> ToBytes_BytePatterns => new()
        {
            { TestBytesInt_LittleEndian, 450,   ProcessorType.INTEL },
            { TestBytesInt_LittleEndian, 450,   ProcessorType.DEC },
            { new byte[] { 0x3E, 0xFE }, -450,  ProcessorType.INTEL },
            { new byte[] { 0x00, 0x80 }, -32768, ProcessorType.INTEL },
            { TestBytesInt_BigEndian,    450,   ProcessorType.SIG_MIPS },
        };

        [Theory]
        [MemberData(nameof(ToBytes_BytePatterns))]
        public void ToBytes_ReturnsExpectedBytes(byte[] expected, int value, ProcessorType processor)
            => Assert.Equal(expected, C3dBytesConvertor.ToBytes(value, processor));

        // ------------------------------------------------------------------
        // ToFloat — explicit byte patterns
        // ------------------------------------------------------------------

        public static TheoryData<float, byte[], ProcessorType> ToFloat_BytePatterns => new()
        {
            { 50f, TestBytesFloat_INTEL,   ProcessorType.INTEL },
            { 50f, TestBytesFloat_SIGMIPS, ProcessorType.SIG_MIPS },
            { 50f, TestBytesFloat_DEC,     ProcessorType.DEC },
            { 0f,  new byte[] { 0x00, 0x00, 0x00, 0x00 }, ProcessorType.INTEL },
            { -50f, new byte[] { 0x00, 0x00, 0x48, 0xC2 }, ProcessorType.INTEL },
        };

        [Theory]
        [MemberData(nameof(ToFloat_BytePatterns))]
        public void ToFloat_ReturnsExpectedValue(float expected, byte[] bytes, ProcessorType processor)
            => Assert.Equal(expected, C3dBytesConvertor.ToFloat(bytes, processor));

        // NOTE: assumes ToBytes(float) emits true DEC F-floating for ProcessorType.DEC,
        // matching the ToFloat(DEC) fixture above. If the writer emits IEEE with swapped
        // byte order instead, change TestBytesFloat_DEC accordingly — but decide which
        // behaviour is intended and document it here.

        public static TheoryData<byte[], float, ProcessorType> ToBytes_BytePatternsFloat => new()
        {
            { TestBytesFloat_INTEL,   50f, ProcessorType.INTEL },
            { TestBytesFloat_SIGMIPS, 50f, ProcessorType.SIG_MIPS },
            { TestBytesFloat_DEC,     50f, ProcessorType.DEC },
        };

        [Theory]
        [MemberData(nameof(ToBytes_BytePatternsFloat))]
        public void ToBytesFloat_ReturnsExpectedBytes(byte[] expected, float value, ProcessorType processor)
            => Assert.Equal(expected, C3dBytesConvertor.ToBytes(value, processor));

        // ------------------------------------------------------------------
        // Round trips — both directions through the convertor agree
        // ------------------------------------------------------------------

        public static TheoryData<int, ProcessorType> IntRoundTrip => new()
        {
            { 450,          ProcessorType.INTEL },
            { -450,         ProcessorType.INTEL },
            { 0,            ProcessorType.INTEL },
            { short.MaxValue, ProcessorType.INTEL },
            { short.MinValue, ProcessorType.INTEL },
            { 450,          ProcessorType.SIG_MIPS },
            { -450,         ProcessorType.SIG_MIPS },
            { 450,          ProcessorType.DEC },
        };

        [Theory]
        [MemberData(nameof(IntRoundTrip))]
        public void ToBytes_ThenToInt_ReturnsOriginal(int value, ProcessorType processor)
            => Assert.Equal(value, C3dBytesConvertor.ToInt(C3dBytesConvertor.ToBytes(value, processor), processor));

        public static TheoryData<float, ProcessorType> FloatRoundTrip => new()
        {
            { 50f,        ProcessorType.INTEL },
            { -50f,       ProcessorType.INTEL },
            { 0f,         ProcessorType.INTEL },
            { 1234.5679f, ProcessorType.INTEL },
            { float.Epsilon, ProcessorType.INTEL },
            { 50f,        ProcessorType.SIG_MIPS },
            { -50f,       ProcessorType.SIG_MIPS },
            { 50f,        ProcessorType.DEC },
        };

        [Theory]
        [MemberData(nameof(FloatRoundTrip))]
        public void ToBytes_ThenToFloat_ReturnsOriginal(float value, ProcessorType processor)
            => Assert.Equal(value, C3dBytesConvertor.ToFloat(C3dBytesConvertor.ToBytes(value, processor), processor));

        // ------------------------------------------------------------------
        // ToUInt — unsigned 16-bit decoding
        // ------------------------------------------------------------------

        public static TheoryData<uint, byte[], ProcessorType> ToUInt_BytePatterns => new()
        {
            { 65535u, new byte[] { 0xFF, 0xFF }, ProcessorType.INTEL },
            { 0u,     new byte[] { 0x00, 0x00 }, ProcessorType.INTEL },
            { 60000u, new byte[] { 0x60, 0xEA }, ProcessorType.INTEL },
            { 32768u, new byte[] { 0x00, 0x80 }, ProcessorType.INTEL },   // the signed/unsigned pivot
            { 450u,   TestBytesInt_LittleEndian, ProcessorType.INTEL },
        };

        [Theory]
        [MemberData(nameof(ToUInt_BytePatterns))]
        public void ToUInt_ReturnsUnsignedValue(uint expected, byte[] bytes, ProcessorType processor)
            => Assert.Equal(expected, (uint)C3dBytesConvertor.ToUInt(bytes, processor));

        // Same 16 bits decoded as signed vs unsigned differ by exactly 65536,
        // which pins the relationship between the two decoders.

        public static TheoryData<short, ushort> SignedUnsignedSameBits => new()
        {
            { 0,              0 },
            { 1,              1 },
            { short.MaxValue, 32767 },
            { short.MinValue, 32768 },
            { -1,             65535 },
            { -2,             65534 },
        };

        [Theory]
        [MemberData(nameof(SignedUnsignedSameBits))]
        public void ToInt_AndToUInt_SameBits_DifferBy65536(short signed, ushort unsigned)
        {
            byte[] bytes = new byte[2];
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(bytes, signed);

            Assert.Equal(signed, C3dBytesConvertor.ToInt(bytes, ProcessorType.INTEL));
            Assert.Equal(unsigned, C3dBytesConvertor.ToUInt(bytes, ProcessorType.INTEL));
        }

        // ------------------------------------------------------------------
        // Failure paths
        // ------------------------------------------------------------------

        public static TheoryData<byte[], ProcessorType> InvalidInput => new()
        {
            // Too short
            { new byte[] { 0xC2 },    ProcessorType.INTEL },
            { new byte[] { 0x48 },    ProcessorType.INTEL },
            { Array.Empty<byte>(),    ProcessorType.INTEL },
            // TODO: sort this issue for the check.I need boundary check not size check I suppose
            //// Too long for a 16-bit read
            //{ new byte[] { 0xC2, 0x01, 0x00 }, ProcessorType.INTEL },
            // Unknown processor cannot select a byte order
            { TestBytesInt_LittleEndian, ProcessorType.UNKNOWN },
            { TestBytesFloat_INTEL,      ProcessorType.UNKNOWN },
        };

        [Theory]
        [MemberData(nameof(InvalidInput))]
        public void ToInt_InvalidInput_Throws(byte[] bytes, ProcessorType processor)
            => Assert.ThrowsAny<ArgumentException>(
                () => C3dBytesConvertor.ToInt(bytes, processor));

        [Theory]
        [MemberData(nameof(InvalidInput))]
        public void ToFloat_InvalidInput_Throws(byte[] bytes, ProcessorType processor)
            => Assert.ThrowsAny<ArgumentException>(
                () => C3dBytesConvertor.ToFloat(bytes, processor));

        [Fact]
        public void ToInt_UnknownProcessor_Throws()
            => Assert.Throws<UnknownProcessorTypeException>(
                () => C3dBytesConvertor.ToInt(TestBytesInt_LittleEndian, ProcessorType.UNKNOWN));
    }
}