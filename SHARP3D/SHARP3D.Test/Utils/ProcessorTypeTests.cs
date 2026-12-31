using SHARP3D.Utils.Enum;


namespace SHARP3D.Test.Utils
{
    public class ProcessorTypeTests
    {
        public static TheoryData<int, ProcessorType> Cases => new()
        {
            { 0x54, ProcessorType.INTEL },
            { 0x55, ProcessorType.DEC },
            { 0x56, ProcessorType.SIG_MIPS },
            { 0x00, ProcessorType.UNKNOWN },
            { 0x32, ProcessorType.UNKNOWN },
            { 0x53, ProcessorType.UNKNOWN },   // just below INTEL
            { 0x57, ProcessorType.UNKNOWN },   // just above SIG_MIPS
            { 0xFF, ProcessorType.UNKNOWN },
            { -1,   ProcessorType.UNKNOWN },
        };

        [Theory]
        [MemberData(nameof(Cases))]
        public void FromInt_Returns_Correct_ProcessorType(int value, ProcessorType expected)
            => Assert.Equal(expected, ProcessorTypeHelper.FromInt(value));

        [Theory]
        [MemberData(nameof(Cases))]
        public void FromByte_Returns_Correct_ProcessorType(int value, ProcessorType expected)
        {
            if (value is < 0 or > 255) return;          // or filter in the data
            Assert.Equal(expected, ProcessorTypeHelper.FromByte((byte)value));
        }
    }
}