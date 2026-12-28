using SHARP3D.Utils.Enum;
namespace SHARP3D.Utils.Logic


{
    internal class Fortran
    {
        internal static Array VectorToMatrix<T>(
            byte[] vector, int[] dimensions, C3dParameterDataType dataType, ProcessorType processor = ProcessorType.UNKNOWN)
        {
            ArgumentNullException.ThrowIfNull(vector);
            ArgumentNullException.ThrowIfNull(dimensions);
            if (dimensions.Length == 0) throw new ArgumentException("Dimensions can't be empty.", nameof(dimensions));
            if (dimensions.Any(d => d <= 0)) throw new ArgumentException("Dimensions must be positive.", nameof(dimensions));

            int elementSize = ElementSize(dataType);           // also rejects unsupported types

            if (processor == ProcessorType.UNKNOWN &&
                dataType is C3dParameterDataType.INT16 or C3dParameterDataType.UINT16 or C3dParameterDataType.FLOAT32)
                throw new ArgumentException($"A processor byte order is required for {dataType}.", nameof(processor));

            long expected = (long)elementSize * dimensions.Aggregate(1L, (a, d) => a * d);
            if (vector.Length != expected)
                throw new ArgumentException(
                    $"Vector length {vector.Length} does not match dimensions x element size ({expected}).", nameof(vector));

            Array matrix = Array.CreateInstance(typeof(T), dimensions);
            int[] indices = new int[dimensions.Length];
            for (int i = 0, n = 0; i < vector.Length; i += elementSize, n++)
            {
                int remaining = n;
                for (int d = 0; d < dimensions.Length; d++)
                {
                    indices[d] = remaining % dimensions[d];
                    remaining /= dimensions[d];
                }
                matrix.SetValue(Convert(dataType, vector.AsSpan(i, elementSize), processor), indices);
            }
            return matrix;
        }

        private static int ElementSize(C3dParameterDataType t) => t switch
        {
            C3dParameterDataType.CHAR => 1,
            C3dParameterDataType.BYTE => 1,
            C3dParameterDataType.INT16 => 2,
            C3dParameterDataType.UINT16 => 2,
            C3dParameterDataType.FLOAT32 => 4,
            _ => throw new ArgumentException($"Unsupported data type {t}.", nameof(t)),
        };

        private static object Convert(
            C3dParameterDataType type,
            ReadOnlySpan<byte> slice,
            ProcessorType processor) => type switch
        {
            C3dParameterDataType.CHAR => (char)slice[0],
            C3dParameterDataType.BYTE => slice[0],
            C3dParameterDataType.INT16 => C3dBytesConvertor.ToInt(slice.ToArray(), processor),
            C3dParameterDataType.UINT16 => C3dBytesConvertor.ToUInt(slice.ToArray(), processor),
            C3dParameterDataType.FLOAT32 => C3dBytesConvertor.ToFloat(slice.ToArray(), processor),
            _ => throw new ArgumentException($"Unsupported data type {type}.", nameof(type)),
        };
    }
}
