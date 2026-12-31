using SHARP3D.Utils.Enum;
using System.Reflection.Metadata.Ecma335;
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
            Type expectedType = ClrType(dataType);
            if (typeof(T) != expectedType)
                throw new ArgumentException(
                    $"Type argument {typeof(T).Name} does not match C3D data type {dataType} (expected {expectedType.Name}).",
                    nameof(T));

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

        private static Type ClrType(C3dParameterDataType t) => t switch
        {
            C3dParameterDataType.CHAR => typeof(char),
            C3dParameterDataType.BYTE => typeof(byte),
            C3dParameterDataType.INT16 => typeof(int),
            C3dParameterDataType.UINT16 => typeof(int),
            C3dParameterDataType.FLOAT32 => typeof(float),
            _ => throw new ArgumentException($"Unsupported data type {t}.", nameof(t)),
        };

        private static object Convert(
            C3dParameterDataType type,
            ReadOnlySpan<byte> slice,
            ProcessorType processor)
        {
            switch(type)
            {
                case C3dParameterDataType.CHAR:
                    return (char)slice[0];
                case C3dParameterDataType.BYTE:
                    return slice[0];
                case C3dParameterDataType.INT16:
                    return C3dBytesConvertor.ToInt(slice.ToArray(), processor);
                case C3dParameterDataType.UINT16:
                    return C3dBytesConvertor.ToUInt(slice.ToArray(), processor);
                case C3dParameterDataType.FLOAT32:
                    return C3dBytesConvertor.ToFloat(slice.ToArray(), processor);
                default:
                    throw new ArgumentException($"Unsupported data type {type}.", nameof(type));
            };
        }
    }
}
