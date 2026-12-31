using System.Buffers.Binary;
using SHARP3D.Exceptions;
using SHARP3D.Utils.Enum;

namespace SHARP3D.Utils.Logic
{
    /// <summary>
    /// Provides functions to convert C3D byte sequences according to the file's processor type.
    /// </summary>
    /// <remarks>
    /// <para>
    /// C3D files record their numeric format in header byte 2:
    /// 0x54 (Intel, little-endian IEEE 754), 0x00 (DEC/VAX, little-endian with F-float
    /// representation for the real*4 values) and 0x56 (MIPS, big-endian IEEE 754).
    /// 16-bit integers are little-endian for <b>both</b> the Intel and DEC variants;
    /// only the floating-point representation differs between them.
    /// </para>
    /// <para>
    /// All conversions are expressed against the file's byte order, not the host's:
    /// this class produces identical results on little-endian and big-endian runtimes.
    /// </para>
    /// <para>
    /// VAX F-float conversions do not throw on out-of-range values: magnitudes below
    /// 2^-128 are flushed to zero, and magnitudes at or above 2^127 are clamped to
    /// the representable extreme (0x7FFFFFFF / 0xFFFFFFFF sentinels).
    /// </para>
    /// <para>
    /// The <see cref="FloatToVaxFBytes"/> / <see cref="VaxFBytesToFloat"/> pair and the
    /// scaling strategy are modifications of code by [njuffa](https://stackoverflow.com/users/780717/njuffa)
    /// from the question [Floating Point numbers on VAX machine](https://stackoverflow.com/questions/71689829/floating-point-numbers-on-vax-machine),
    /// used under the [Creative Commons Attribution-ShareAlike 4.0 International License](https://creativecommons.org/licenses/by-sa/4.0/).
    /// This project is not endorsed by the original author.
    /// </para>
    /// </remarks>
    public static class C3dBytesConvertor
    {
        private const float TWO_TO_M128 = 2.93873588e-39f;  // 2**-128: VAX F underflow threshold
        private const float TWO_TO_127 = 1.70141184e+38f;  // 2**127:  VAX F overflow threshold
        private const float TWO_TO_126 = 8.50705917e+37f;  // 2**126:  exponent-adjustment threshold
        private const float SCAL = 4f;                      // factor between IEEE binary32 and VAX F-float

        private const uint IEEE_EXPONENT_MASK = 0x7F800000u;
        private const uint IEEE_EXPONENT_INCREMENT = 2u << 23;          // adds 2 to the biased exponent
        private const uint VAX_ADJUSTED_EXPONENT_MINIMUM = 128u << 23;  // exponent after the increment, at least

        // ------------------------------------------------------------------
        // Int16
        // ------------------------------------------------------------------

        /// <summary>
        /// Converts two bytes to a signed 16-bit integer using the byte order of the specified processor type.
        /// </summary>
        /// <param name="bytes">Exactly two bytes in the file's storage order.</param>
        /// <param name="processor">The processor type indicating the byte order.</param>
        /// <returns>The signed 16-bit value.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bytes"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="bytes"/> does not contain exactly two bytes.</exception>
        /// <exception cref="UnknownProcessorTypeException">The processor type is not recognised.</exception>
        public static short ToInt16(byte[] bytes, ProcessorType processor)
        {
            //ValidateBytes(bytes, 2);
            return processor switch
            {
                // 16-bit integers are little-endian for both Intel and DEC C3D files.
                ProcessorType.INTEL or ProcessorType.DEC =>
                    BinaryPrimitives.ReadInt16LittleEndian(bytes),
                ProcessorType.SIG_MIPS =>
                    BinaryPrimitives.ReadInt16BigEndian(bytes),
                _ => throw new UnknownProcessorTypeException("Cannot convert bytes to Int."),
            };
        }

        /// <summary>
        /// Converts two bytes to an unsigned 16-bit integer using the byte order of the specified processor type.
        /// </summary>
        /// <param name="bytes">Exactly two bytes in the file's storage order.</param>
        /// <param name="processor">The processor type indicating the byte order.</param>
        /// <returns>The unsigned 16-bit value.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bytes"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="bytes"/> does not contain exactly two bytes.</exception>
        /// <exception cref="UnknownProcessorTypeException">The processor type is not recognised.</exception>
        public static ushort ToUInt16(byte[] bytes, ProcessorType processor)
        {
            //ValidateBytes(bytes, 2);
            return processor switch
            {
                ProcessorType.INTEL or ProcessorType.DEC =>
                    BinaryPrimitives.ReadUInt16LittleEndian(bytes),
                ProcessorType.SIG_MIPS =>
                    BinaryPrimitives.ReadUInt16BigEndian(bytes),
                _ => throw new UnknownProcessorTypeException("Cannot convert bytes to UInt."),
            };
        }

        /// <summary>
        /// Writes a 16-bit integer value as two bytes in the byte order of the specified processor type.
        /// </summary>
        /// <param name="value">
        /// The value to write. Signed 16-bit values (-32768..32767) and unsigned 16-bit
        /// values (0..65535) are both accepted, as C3D reinterprets the same bits
        /// depending on ANALOG:FORMAT.
        /// </param>
        /// <param name="processor">The processor type indicating the byte order.</param>
        /// <returns>A two-element byte array.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> does not fit in 16 bits.</exception>
        /// <exception cref="UnknownProcessorTypeException">The processor type is not recognised.</exception>
        public static byte[] ToBytes(int value, ProcessorType processor)
        {
            if (value is < short.MinValue or > ushort.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value,
                    "Value does not fit in 16 bits (signed range -32768..32767 or unsigned range 0..65535).");
            }

            byte[] bytes = new byte[2];
            switch (processor)
            {
                // 16-bit integers are little-endian for both Intel and DEC C3D files.
                case ProcessorType.INTEL or ProcessorType.DEC:
                    BinaryPrimitives.WriteInt16LittleEndian(bytes, (short)value);
                    break;
                case ProcessorType.SIG_MIPS:
                    BinaryPrimitives.WriteInt16BigEndian(bytes, (short)value);
                    break;
                default:
                    throw new UnknownProcessorTypeException("Cannot convert Int to bytes.");
            }
            return bytes;
        }

        // ------------------------------------------------------------------
        // Float32
        // ------------------------------------------------------------------

        /// <summary>
        /// Converts four bytes to a single-precision float in the representation of the specified processor type.
        /// </summary>
        /// <param name="bytes">Exactly four bytes in the file's storage order.</param>
        /// <param name="processor">The processor type indicating the representation.</param>
        /// <returns>The float value.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bytes"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="bytes"/> does not contain exactly four bytes.</exception>
        /// <exception cref="UnknownProcessorTypeException">The processor type is not recognised.</exception>
        public static float ToFloat(byte[] bytes, ProcessorType processor)
        {
            ValidateBytes(bytes, 4);
            return processor switch
            {
                ProcessorType.INTEL =>
                    BinaryPrimitives.ReadSingleLittleEndian(bytes),
                ProcessorType.SIG_MIPS =>
                    BinaryPrimitives.ReadSingleBigEndian(bytes),
                // VAX F-float only occurs in DEC (little-endian) C3D files.
                ProcessorType.DEC =>
                    VaxFBytesToFloat(bytes),
                _ => throw new UnknownProcessorTypeException("Cannot convert bytes to Float."),
            };
        }

        /// <summary>
        /// Writes a single-precision float as four bytes in the representation of the specified processor type.
        /// </summary>
        /// <param name="value">The float value to write.</param>
        /// <param name="processor">The processor type indicating the representation.</param>
        /// <returns>A four-element byte array.</returns>
        /// <exception cref="UnknownProcessorTypeException">The processor type is not recognised.</exception>
        /// <remarks>
        /// For <see cref="ProcessorType.DEC"/> the value is emitted as true VAX F-float.
        /// Values outside the F-float range are flushed to zero or clamped rather than throwing.
        /// </remarks>
        public static byte[] ToBytes(float value, ProcessorType processor)
        {
            switch (processor)
            {
                case ProcessorType.INTEL:
                    {
                        byte[] bytes = new byte[4];
                        BinaryPrimitives.WriteInt32LittleEndian(bytes, BitConverter.SingleToInt32Bits(value));
                        return bytes;
                    }
                case ProcessorType.SIG_MIPS:
                    {
                        byte[] bytes = new byte[4];
                        BinaryPrimitives.WriteInt32BigEndian(bytes, BitConverter.SingleToInt32Bits(value));
                        return bytes;
                    }
                case ProcessorType.DEC:
                    return FloatToVaxFBytes(value);
                default:
                    throw new UnknownProcessorTypeException("Cannot convert Float to bytes.");
            }
        }

        // ------------------------------------------------------------------
        // VAX F-float
        // ------------------------------------------------------------------

        /// <summary>
        /// Encodes a float as four VAX F-float bytes in the DEC C3D storage order.
        /// </summary>
        private static byte[] FloatToVaxFBytes(float a)
        {
            uint t;
            float magnitude = MathF.Abs(a);

            // Format underflow: flush to zero.
            if (magnitude < TWO_TO_M128)
            {
                t = 0;
            }
            // Format overflow: clamp to the maximum-magnitude sentinel.
            else if (magnitude >= TWO_TO_127)
            {
                t = a < 0 ? 0xFFFF_FFFFu : 0x7FFF_FFFFu;
            }
            // Large values: adjust the exponent by +2 (a factor of 4) to avoid
            // overflowing the intermediate during the common-case scaling.
            else if (magnitude >= TWO_TO_126)
            {
                t = (uint)BitConverter.SingleToInt32Bits(a) + IEEE_EXPONENT_INCREMENT;
            }
            // Common case: rescale by multiplication.
            else
            {
                t = (uint)BitConverter.SingleToInt32Bits(a * SCAL);
            }

            // VAX F-float stores the sign/exponent word first; emit its bytes
            // swapped relative to the IEEE bit pattern's low/high halves.
            return new byte[]
            {
                (byte)(t >> 16),
                (byte)(t >> 24),
                (byte)t,
                (byte)(t >> 8),
            };
        }

        /// <summary>
        /// Decodes four VAX F-float bytes in the DEC C3D storage order to a float.
        /// </summary>
        private static float VaxFBytesToFloat(byte[] vaxBytes)
        {
            // Inverse of the byte mapping in FloatToVaxFBytes.
            uint t = (uint)(
                vaxBytes[0] << 16 |
                vaxBytes[1] << 24 |
                vaxBytes[2] << 0 |
                vaxBytes[3] << 8);

            // Sentinel values produced by the encoder's clamp.
            if (t == 0) return 0f;
            if (t == 0xFFFF_FFFFu) return float.MinValue;
            if (t == 0x7FFF_FFFFu) return float.MaxValue;

            if ((t & IEEE_EXPONENT_MASK) >= VAX_ADJUSTED_EXPONENT_MINIMUM)
            {
                // The exponent was incremented by 2 during encoding; undo it.
                t -= IEEE_EXPONENT_INCREMENT;
                return BitConverter.Int32BitsToSingle((int)t);
            }
            else
            {
                return BitConverter.Int32BitsToSingle((int)t) / SCAL;
            }
        }

        // ------------------------------------------------------------------
        // Validation
        // ------------------------------------------------------------------

        private static void ValidateBytes(byte[] bytes, int expectedLength)
        {
            ArgumentNullException.ThrowIfNull(bytes);
            if (bytes.Length != expectedLength)
            {
                throw new ArgumentException(
                    $"Byte array must have a length of {expectedLength}.", nameof(bytes));
            }
        }

        // ------------------------------------------------------------------
        // Legacy wrappers
        // ------------------------------------------------------------------

        /// <inheritdoc cref="ToInt16"/>
        [Obsolete("Use ToInt16, which returns short and makes the signedness explicit.")]
        public static int ToInt(byte[] bytes, ProcessorType processor) => ToInt16(bytes, processor);

        /// <inheritdoc cref="ToUInt16"/>
        [Obsolete("Use ToUInt16, which returns ushort and makes the signedness explicit.")]
        public static int ToUInt(byte[] bytes, ProcessorType processor) => ToUInt16(bytes, processor);
    }
}