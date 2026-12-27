using SHARP3D.IO.Parameter.General;
using SHARP3D.Utils.Abstractions;
using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;

namespace SHARP3D.Model.Parameter
{
    /// <summary>
    /// A single named parameter of a C3D parameter group, as exposed by the
    /// parsed in-memory model (as opposed to <see cref="C3dFileParameter"/>,
    /// which represents the raw on-disk form).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A parameter lives inside exactly one group (e.g. "POINT", "ANALOG"),
    /// identified by <see cref="Group"/>, and carries its payload in
    /// <see cref="Data"/>: an array of up to 7 dimensions of primitives
    /// or strings, stored in Fortran (column-major) order as required by
    /// the C3D format.
    /// </para>
    /// <para>
    /// <see cref="Group"/> is immutable and must be assigned before
    /// <see cref="Name"/> during construction, because the
    /// <see cref="Name"/> setter validates against the reserved-parameter
    /// rules of that group.
    /// </para>
    /// </remarks>
    public class C3dParameter : C3dParameterBase
    {
        /// <summary>
        /// The name of the group this parameter belongs to (e.g. "POINT").
        /// Uppercased on construction; immutable for the lifetime of the
        /// parameter, since a parameter only ever lives in one group.
        /// </summary>
        public string Group { get; }

        private string _name = "UNKNOWN";

        /// <summary>
        /// The parameter name, uppercased on assignment.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="value"/> is null or whitespace, or
        /// when it matches one of the reserved-parameter patterns defined
        /// for this parameter's <see cref="Group"/>.
        /// </exception>
        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Parameter name cannot be null or whitespace.");
                }
                // Reserved-parameter check: Group is immutable and assigned
                // before Name in every constructor, so it is always set here.
                string[] regexParametersList = new string[] { };
                if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(Group, out regexParametersList))
                {
                    foreach (string regexParameter in regexParametersList)
                    {
                        if (Regex.IsMatch(value, regexParameter))
                        {
                            throw new ArgumentException($"Parameter '{value}' cannot be created in this group {Group}. See documentation about reserved parameter and how to interact with them.");
                        }
                    }
                }
                _name = value.ToUpper();
            }
        }

        /// <summary>
        /// A human-readable description of the parameter's purpose.
        /// Defaults to a placeholder when the file provides none.
        /// </summary>
        public string Description { get; set; } = "No Description provided.";

        private Array _data = new int[] { };

        /// <summary>
        /// The parameter's payload: an array of primitives or strings,
        /// of up to 7 dimensions (6 for string arrays, which gain one
        /// dimension when padded to chars), stored in Fortran
        /// (column-major) order as required by the C3D format.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="value"/> is null or empty.
        /// </exception>
        public Array Data
        {
            get => _data;
            set
            {
                if (value == null || value.Length == 0)
                {
                    throw new ArgumentException("Parameter data cannot be empty or null.");
                }
                _data = value;
            }
        }

        /// <summary>
        /// The length of <see cref="Data"/> along each of its dimensions.
        /// Computed on access, so it can never drift out of sync with the
        /// stored data.
        /// </summary>
        public int[] Dimensions => GetDimensions(_data);

        /// <summary>
        /// Whether this parameter is locked: C3D files mark certain
        /// parameters as locked, meaning writers should treat them as
        /// read-only.
        /// </summary>
        public bool Locked { get; set; } = false;

        /// <summary>
        /// Creates a parameter from raw values.
        /// </summary>
        /// <param name="group">
        /// Name of the group the parameter belongs to. Uppercased and
        /// stored immutably.
        /// </param>
        /// <param name="name">
        /// Parameter name. Uppercased; rejected if it collides with a
        /// reserved parameter of <paramref name="group"/>.
        /// </param>
        /// <param name="data">
        /// Payload array of primitives or strings.</param>
        /// <param name="isFortranOrdered">
        /// <see langword="true"/> if <paramref name="data"/> is already in
        /// Fortran (column-major) order; <see langword="false"/> (default)
        /// if it is in row-major order and must be transposed.
        /// </param>
        /// <param name="description">Human-readable description.</param>
        /// <param name="locked">Whether the parameter is marked locked.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the name is invalid or reserved for
        /// <paramref name="group"/>, when <paramref name="data"/> is null,
        /// exceeds 7 dimensions (6 for string arrays, which gain one
        /// dimension when padded to chars), or its base element type is
        /// neither primitive nor string.
        /// </exception>
        public C3dParameter(
            string group,
            string name,
            Array data,
            bool isFortranOrdered = false,
            string description = "No Description provided.",
            bool locked = false
            )
        {
            // Group MUST be assigned before Name (the Name setter's
            // reserved-parameter check depends on it).
            Group = group.ToUpper();
            Name = name; // the setter normalizes to uppercase
            Description = description;
            Locked = locked;

            InitializeData(data, isFortranOrdered);
        }

        /// <summary>
        /// Creates a model parameter from the raw file representation of
        /// the same parameter, preserving its description and lock state.
        /// </summary>
        /// <param name="groupName">
        /// Name of the group the parameter belongs to. Uppercased and
        /// stored immutably.
        /// </param>
        /// <param name="parameter">The raw file-side parameter to convert.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the name is invalid or reserved for
        /// <paramref name="groupName"/>, or when
        /// <paramref name="parameter"/>'s data exceeds the dimension limit
        /// or its base element type is neither primitive nor string.
        /// </exception>
        public C3dParameter(string groupName, C3dFileParameter parameter)
        {
            // Group MUST be assigned before Name (the Name setter's
            // reserved-parameter check depends on it).
            Group = groupName.ToUpper();
            Name = parameter.Name; // the setter normalizes to uppercase
            Description = parameter.Description;
            Locked = parameter.Locked;

            // The file-side array is already in file (column-major) order,
            // so no transposition is applied here.
            InitializeData(parameter.Data, isFortranOrdered: true);
        }

        /// <summary>
        /// Shared validation and storage for the incoming data array:
        /// checks C3D rank and type constraints, pads strings to char
        /// arrays and converts to Fortran (column-major) order when needed.
        /// Called by every constructor.
        /// </summary>
        /// <param name="data">The payload array to validate and store.</param>
        /// <param name="isFortranOrdered">
        /// Whether <paramref name="data"/> is already in Fortran
        /// (column-major) order.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="data"/> is null, has more than 7
        /// dimensions (more than 6 for string arrays, which gain one
        /// dimension when padded to chars), or has a base element type
        /// that is neither primitive nor string.
        /// </exception>
        private void InitializeData(Array data, bool isFortranOrdered)
        {
            if (data == null)
            {
                throw new ArgumentException("Parameter data cannot be null.");
            }

            // C3D supports up to 7 dimensions.
            if (data.Rank > 7)
            {
                throw new ArgumentException("C3d only support data array of up to 7 dimensions.");
            }

            if (!ArrayUtils.IsBaseElementPrimitive(data))
            {
                throw new ArgumentException($"Only primitive types and string are supported. {ArrayUtils.GetTypeBaseElement(data)} is unsupported.");
            }

            if (ArrayUtils.IsBaseElementString(data))
            {
                // Padding each string to a char array adds one dimension,
                // so a string array must keep room for it within the 7-dimension limit.
                if (data.Rank > 6)
                {
                    throw new ArgumentException("C3d only support data array of up to 7 dimensions after padding strings to char.");
                }
                Array padded = StringArrayPadder.PadStringsToChar(data);
                Data = isFortranOrdered ? padded : padded.ToFortranColumnMajor();
            }
            else
            {
                Data = isFortranOrdered ? data : data.ToFortranColumnMajor();
            }
        }

        /// <summary>
        /// Computes the length of an array along each of its dimensions.
        /// </summary>
        /// <param name="data">The array to measure.</param>
        /// <returns>An array whose element <c>i</c> is
        /// <c>data.GetLength(i)</c>.</returns>
        private static int[] GetDimensions(Array data)
        {
            int[] dims = new int[data.Rank];
            for (int i = 0; i < data.Rank; i++)
            {
                dims[i] = data.GetLength(i);
            }
            return dims;
        }

        /// <summary>
        /// Returns the (possibly multidimensional) array's base element
        /// type, e.g. <see cref="float"/> for a <c>float[,,]</c>.
        /// </summary>
        internal Type GetDataType()
        {
            return ArrayUtils.GetElementType(_data);
        }
    }
}
