namespace SHARP3D.Utils.Abstractions
{
    public abstract class C3dParameterBase
    {
        protected string _name = "UNKNOWN";

        /// <summary>
        /// <para>
        /// Byte position: 3. Length: n
        /// </para>
        /// The name of the parameter, in ASCII character.
        /// </summary>
        virtual public string Name { 
            get => _name;
            set 
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Parameter name cannot be null or whitespace.");
                }
                _name = value.ToUpper();
            }   
        }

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

        protected Array _data = new int[] { };

        /// <summary>
        /// <para>
        /// Byte position: 3 + n + 4 + d. Length: t
        /// </para>
        /// The data associated with the parameter.
        /// </summary>
        virtual public Array Data { get => _data; set => _data = value; }

        protected C3dParameterBase() { }
    }
}
