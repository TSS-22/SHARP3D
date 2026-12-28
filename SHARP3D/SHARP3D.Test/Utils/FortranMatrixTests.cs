using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;

namespace SHARP3D.Test.Utils
{
    public class FortranMatrixTests
    {
        // ---------------- fixtures ----------------

        // 3 x 4 x 2 Fortran-ordered sample: index 0 varies fastest.
        private static readonly int[] Mat3dDimensions = { 3, 4, 2 };

        private static readonly float[] Mat3dVals =
        {
            520.045104980469f, 1242.16943359375f, 0.621867537498474f,
            57.0462799072266f, 1243.19958496094f, 0.6211076996987f,
            58.1764984130859f, 1751.1962890625f,  2.08121299743652f,
            521.17529296875f,  1750.16613769531f, 2.08197283744812f,
            53.6554870605469f, 1139.998046875f,   1.92042636871338f,
            516.643188476563f, 1143.31591796875f, 1.28802752494812f,
            520.282470703125f, 635.330139160156f, 0.181368887424469f,
            57.2947692871094f, 632.011840820313f, 0.813767731189728f
        };

        private static readonly byte[] Mat3dBytes =
        {
            0xE3, 0x02, 0x02, 0x44,
            0x6C, 0x45, 0x9B, 0x44,
            0xB6, 0x32, 0x1F, 0x3F,
            0x64, 0x2F, 0x64, 0x42,
            0x63, 0x66, 0x9B, 0x44,
            0xEA, 0x00, 0x1F, 0x3F,
            0xBC, 0xB4, 0x68, 0x42,
            0x48, 0xE6, 0xDA, 0x44,
            0x98, 0x32, 0x05, 0x40,
            0x38, 0x4B, 0x02, 0x44,
            0x51, 0xC5, 0xDA, 0x44,
            0x0B, 0x3F, 0x05, 0x40,
            0x38, 0x9F, 0x56, 0x42,
            0xF0, 0x7F, 0x8E, 0x44,
            0x88, 0xD0, 0xF5, 0x3F,
            0x2A, 0x29, 0x01, 0x44,
            0x1C, 0xEA, 0x8E, 0x44,
            0x16, 0xDE, 0xA4, 0x3F,
            0x14, 0x12, 0x02, 0x44,
            0x21, 0xD5, 0x1E, 0x44,
            0xC4, 0xB8, 0x39, 0x3E,
            0xD8, 0x2D, 0x65, 0x42,
            0xC2, 0x00, 0x1E, 0x44,
            0x15, 0x53, 0x50, 0x3F
        };

        // ---------------- helpers ----------------

        // Single place where the C# type is chosen for each C3D data type.
        private static Array Decode(
            byte[] bytes,
            int[] dimensions,
            C3dParameterDataType dataType,
            ProcessorType processor = ProcessorType.INTEL) => dataType switch
            {
                C3dParameterDataType.CHAR => Fortran.VectorToMatrix<char>(bytes, dimensions, dataType, processor),
                C3dParameterDataType.BYTE => Fortran.VectorToMatrix<byte>(bytes, dimensions, dataType, processor),
                C3dParameterDataType.INT16 => Fortran.VectorToMatrix<int>(bytes, dimensions, dataType, processor),
                C3dParameterDataType.UINT16 => Fortran.VectorToMatrix<int>(bytes, dimensions, dataType, processor),
                C3dParameterDataType.FLOAT32 => Fortran.VectorToMatrix<float>(bytes, dimensions, dataType, processor),
                _ => throw new ArgumentOutOfRangeException(nameof(dataType), dataType, "No CLR type mapped for this data type.")
            };

        // ---------------- 3D ----------------

        [Fact]
        public void VectorToMatrix_ThreeDimensional_PreservesFortranIndexOrder()
        {
            float[,,] expected = new float[3, 4, 2];
            for (int n = 0; n < Mat3dVals.Length; n++)
            {
                int i = n % Mat3dDimensions[0];
                int j = (n / Mat3dDimensions[0]) % Mat3dDimensions[1];
                int k = n / (Mat3dDimensions[0] * Mat3dDimensions[1]);
                expected[i, j, k] = Mat3dVals[n];
            }

            Array result = Fortran.VectorToMatrix<float>(
                Mat3dBytes, Mat3dDimensions, C3dParameterDataType.FLOAT32, ProcessorType.INTEL);

            float[,,] actual = Assert.IsType<float[,,]>(result);

            Assert.Equal(expected.GetLength(0), actual.GetLength(0));
            Assert.Equal(expected.GetLength(1), actual.GetLength(1));
            Assert.Equal(expected.GetLength(2), actual.GetLength(2));

            for (int i = 0; i < Mat3dDimensions[0]; i++)
                for (int j = 0; j < Mat3dDimensions[1]; j++)
                    for (int k = 0; k < Mat3dDimensions[2]; k++)
                        Assert.Equal(expected[i, j, k], actual[i, j, k], tolerance: 1e-3f);
        }

        // ---------------- 1D ----------------

        public static TheoryData<Array, byte[], C3dParameterDataType> Vec1DData =>
            new()
            {
                { new[] { 'P', 'Q', 'R', 'S', 'T', 'U' },
                  new byte[] { 0x50, 0x51, 0x52, 0x53, 0x54, 0x55 },
                  C3dParameterDataType.CHAR },

                { new byte[] { 128, 129, 130, 131, 132, 133 },
                  new byte[] { 0x80, 0x81, 0x82, 0x83, 0x84, 0x85 },
                  C3dParameterDataType.BYTE },

                { new[] { 123, 124, 125, 126, 127, 128 },
                  new byte[] { 0x7B, 0x00, 0x7C, 0x00, 0x7D, 0x00, 0x7E, 0x00, 0x7F, 0x00, 0x80, 0x00 },
                  C3dParameterDataType.INT16 },

                { new[] { 123.5678f, 124.5678f, 125.5678f, 126.5678f, 127.5678f, 128.5678f },
                  new byte[] { 0xB7, 0x22, 0xF7, 0x42, 0xB7, 0x22, 0xF9, 0x42, 0xB7, 0x22, 0xFB, 0x42,
                               0xB7, 0x22, 0xFD, 0x42, 0xB7, 0x22, 0xFF, 0x42, 0x5B, 0x91, 0x00, 0x43 },
                  C3dParameterDataType.FLOAT32 },
            };

        [Theory]
        [MemberData(nameof(Vec1DData))]
        public void VectorToMatrix_OneDimensional_ReturnsExpected(
            Array expected, byte[] bytes, C3dParameterDataType dataType)
        {
            Array actual = Decode(bytes, new[] { expected.Length }, dataType);

            Assert.Equal(expected.GetType(), actual.GetType());
            Assert.Equal(expected.Cast<object>(), actual.Cast<object>());
        }

        // ---------------- scalar ----------------

        public static TheoryData<Array, byte[], C3dParameterDataType> ScalarData =>
            new()
            {
                { new[] { '@' },                       new byte[] { 0x40 },                         C3dParameterDataType.CHAR },
                { new byte[] { 80 },                   new byte[] { 0x50 },                         C3dParameterDataType.BYTE },
                { new[] { 12345 },                     new byte[] { 0x39, 0x30 },                   C3dParameterDataType.INT16 },
                { new[] { 55.040f },                   new byte[] { 0xF6, 0x28, 0x5C, 0x42 },       C3dParameterDataType.FLOAT32 },
            };

        [Theory]
        [MemberData(nameof(ScalarData))]
        public void VectorToMatrix_Scalar_ReturnsExpected(
            Array expected, byte[] bytes, C3dParameterDataType dataType)
        {
            Array actual = Decode(bytes, new[] { 1 }, dataType);

            Assert.Equal(expected.GetType(), actual.GetType());
            Assert.Equal(expected.Cast<object>(), actual.Cast<object>());
        }

        // ---------------- failure paths ----------------

        public static TheoryData<byte[], int[], C3dParameterDataType, ProcessorType> InvalidInput =>
            new()
            {
                // empty vector
                { Array.Empty<byte>(), new[] { 1 },  C3dParameterDataType.CHAR,    ProcessorType.INTEL },
                // vector shorter than dimensions × element size
                { new byte[] { 1, 2, 3 }, new[] { 2 }, C3dParameterDataType.CHAR,  ProcessorType.INTEL },
                // vector longer than dimensions × element size
                { new byte[] { 1, 2, 3 }, new[] { 2 }, C3dParameterDataType.INT16, ProcessorType.INTEL },
                // no dimensions
                { new byte[] { 1 }, Array.Empty<int>(), C3dParameterDataType.CHAR, ProcessorType.INTEL },
                // zero dimension
                { new byte[] { 1, 2 }, new[] { 0, 2 },  C3dParameterDataType.CHAR, ProcessorType.INTEL },
                // negative dimension
                { new byte[] { 1, 2 }, new[] { 2, -1 }, C3dParameterDataType.CHAR, ProcessorType.INTEL },
                // FLOAT32 requires a known processor
                { new byte[] { 0, 0, 0, 0 }, new[] { 1 }, C3dParameterDataType.FLOAT32, default },
                // INT16 requires a known processor
                { new byte[] { 0, 0 }, new[] { 1 }, C3dParameterDataType.INT16, default },
            };

        [Theory]
        [MemberData(nameof(InvalidInput))]
        public void VectorToMatrix_InvalidInput_ThrowsArgumentException(
            byte[] bytes, int[] dimensions, C3dParameterDataType dataType, ProcessorType processor)
        {
            Assert.Throws<ArgumentException>(
                () => Fortran.VectorToMatrix<float>(bytes, dimensions, dataType, processor));
        }
    }
}