using SHARP3D.Utils.Enum;

namespace SHARP3D.Utils.Structure
{
    public struct C3dFileInfo
    {
        /// <summary>
        /// The path of the C3D File.
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// The length of the C3D File in bytes.
        /// </summary>
        public long FileLength { get; set; }

        /// <summary>
        /// Specifies the type of processor that was used to create the C3D file.
        /// </summary>
        public ProcessorType ProcessorFile { get; set; }

        /// <summary>
        /// Gets or sets the data type used in the C3D file.
        /// </summary>
        public DataType DataTypeFile { get; set; }
        /// <summary>
        /// Gets or sets the pointer to the parameter section in the C3D file.
        /// </summary>
        public int PointerParameterSection { get; set; }

        /// <summary>
        /// Gets or sets the pointer to the data section in the C3D file.
        /// </summary>
        public int PointerDataSection { get; set; }

    }
}
