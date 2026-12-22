using SHARP3D.Utils.Abstractions;
using SHARP3D.Utils.Enum;

namespace SHARP3D.IO.Parameter.General
{
    /// <summary>
    /// Represents a parameter in a C3D file, including its metadata, data type, dimensions, and data.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Byte: 1
    /// Reserved for parameter file use.
    /// </para>
    /// <para>
    /// Byte: 2
    /// Reserved for parameter file use.
    /// </para>
    /// <para>
    /// Byte: 3
    /// Parameter section size in 512 byte blocks.
    /// </para>
    /// <para>
    /// Byte: 4
    /// Processor type.
    /// <para>
    /// Value = 0x53 + processor type
    /// </para>
    /// <para>
    /// Value (in decimal) = 83 + processor type
    /// </para>
    /// <list type="table">
    ///     <item>
    ///         <term>0x54</term>
    ///         <description>Processor type 1: INTEL</description>
    ///     </item>
    ///     <item>
    ///         <term>0x55</term>
    ///         <description>Processor type 2: DEC (VAX,PDP-11)</description>
    ///     </item>
    ///     <item>
    ///         <term>0x56</term>
    ///         <description>Processor type 3: MIPS (SGI/MIPS)</description>
    ///     </item>
    /// </list>
    /// </para>
    /// </remarks>

    public class C3dFileParameter : C3dParameterBase, IEquatable<C3dFileParameter>
    {
        /// <summary>
        /// <para>
        /// Byte position: 1. Length: 1
        /// </para>
        /// The length of the parameter's name.
        /// </summary>
        public sbyte NameLength { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 2. Length: 1
        /// </para>
        /// The unique identifier of the parameter.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3. Length: n
        /// </para>
        /// The name of the parameter, in ASCII character.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n. Length: 2
        /// </para>
        /// An unsigned integer pointer to the next parameter structure in the C3D file.
        /// </summary>
        public int PointerNextParameterStruct { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 2. Length: 1
        /// </para>
        /// The data type of the parameter.
        /// </summary>
        public C3dParameterDataType DataTypeFile { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 3. Length: 1
        /// </para>
        /// The number of dimensions of the parameter's data.
        /// </summary>
        public int NbOfDimensions { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 4. Length: d
        /// </para>
        /// The dimensions of the parameter's data. This can be null if the parameter has no dimensions.
        /// </summary>
        public int[]? Dimensions { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 4 + d. Length: t
        /// </para>
        /// The data associated with the parameter.
        /// </summary>
        public Array Data { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 4 + d + t. Length: 1
        /// </para>
        /// The length of the parameter's description.
        /// </summary>
        public int DescriptionLength { get; set; }

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 4 + d + t + 1. Length: m
        /// </para>
        /// The description of the parameter.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Indicates whether the parameter is locked.
        /// </summary>
        public bool Locked { get; set; }

        /// <summary>
        /// Determines whether the current <see cref="C3dFileParameter"/> instance is equal to another <see cref="C3dFileParameter"/> instance.
        /// </summary>
        /// <param name="other">The <see cref="C3dFileParameter"/> instance to compare with the current instance.</param>
        /// <returns><c>true</c> if the current instance is equal to the <paramref name="other"/> parameter; otherwise, <c>false</c>.</returns>
        public bool Equals(C3dFileParameter other)
        {
            // Compare all value-type fields
            if (NameLength != other.NameLength ||
                Id != other.Id ||
                PointerNextParameterStruct != other.PointerNextParameterStruct ||
                DataTypeFile != other.DataTypeFile ||
                NbOfDimensions != other.NbOfDimensions ||
                DescriptionLength != other.DescriptionLength ||
                Locked != other.Locked)
                return false;

            // Compare string fields (handle null)
            if (!string.Equals(Name, other.Name) ||
                !string.Equals(Description, other.Description))
                return false;

            // Compare Dimensions array (handle null and contents)
            if (Dimensions == null && other.Dimensions == null)
            {
                // Both are null, continue
            }
            else if (Dimensions == null || other.Dimensions == null ||
                     !Dimensions.SequenceEqual(other.Dimensions))
                return false;

            // Compare Data array (handle null and contents)
            if (Data == null && other.Data == null)
            {
                // Both are null, continue
            }
            else if (Data == null || other.Data == null ||
                     Data.Length != other.Data.Length
                    )
            {
                return false;
            }
            else if (Data.Length == other.Data.Length)
            {
                for (int i = 0; i < Data.Length; i++)
                {
                    if (!Equals(Data.GetValue(i), other.Data.GetValue(i)))
                    {
                        return false;
                    }
                }
                
            }
                return true;
        }

        /// <summary>
        /// Determines whether the current <see cref="C3dFileParameter"/> instance is equal to a specified object.
        /// </summary>
        /// <param name="obj">The object to compare with the current instance.</param>
        /// <returns><c>true</c> if the current instance is equal to the <paramref name="obj"/> parameter; otherwise, <c>false</c>.</returns>
        public override bool Equals(object obj)
        {
            return obj is C3dFileParameter other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(NameLength);
            hash.Add(Id);
            hash.Add(Name);
            hash.Add(PointerNextParameterStruct);
            hash.Add(DataTypeFile);
            hash.Add(NbOfDimensions);
            if (Dimensions != null)
                foreach (int d in Dimensions) hash.Add(d);
            if (Data != null)
                for (int i = 0; i < Data.Length; i++) hash.Add(Data.GetValue(i));
            hash.Add(DescriptionLength);
            hash.Add(Description);
            hash.Add(Locked);
            return hash.ToHashCode();
        }

        /// <summary>
        /// Determines whether two specified <see cref="C3dFileParameter"/> instances are equal.
        /// </summary>
        /// <param name="left">The first <see cref="C3dFileParameter"/> instance to compare.</param>
        /// <param name="right">The second <see cref="C3dFileParameter"/> instance to compare.</param>
        /// <returns><c>true</c> if <paramref name="left"/> and <paramref name="right"/> are equal; otherwise, <c>false</c>.</returns>
        public static bool operator ==(C3dFileParameter? left, C3dFileParameter? right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two specified <see cref="C3dFileParameter"/> instances are not equal.
        /// </summary>
        /// <param name="left">The first <see cref="C3dFileParameter"/> instance to compare.</param>
        /// <param name="right">The second <see cref="C3dFileParameter"/> instance to compare.</param>
        /// <returns><c>true</c> if <paramref name="left"/> and <paramref name="right"/> are not equal; otherwise, <c>false</c>.</returns>
        public static bool operator !=(C3dFileParameter? left, C3dFileParameter? right)
        {
            return !left.Equals(right);
        }

    }
}

