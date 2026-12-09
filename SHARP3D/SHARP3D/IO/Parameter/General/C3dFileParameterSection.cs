using SHARP3D.Utils.Abstractions;

namespace SHARP3D.IO.Parameter.General
{
    /// <summary>
    /// References all the groups and parameters in a two-way dictionary for convenience.
    /// </summary>
    /// <remarks>
    /// This class provides methods to retrieve parameter indices, list group parameters, and list all groups.
    /// </remarks>
    public class C3dFileParameterSection : IC3dParameterSection<C3dFileParameterGroup, C3dFileParameter>
    {
        public List<C3dFileParameterGroup> Groups { get; private set; } = new List<C3dFileParameterGroup> { };

        /// <summary>
        /// Initializes a new instance of the <see cref="C3dFileParameterSection"/> class.
        /// </summary>
        public C3dFileParameterSection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="C3dFileParameterSection"/> class using a list of <see cref="C3dFileParameterGroup"/>.
        /// </summary>
        /// <param name="c3dFileParameters">The list of <see cref="C3dFileParameterGroup"/> to populate the collection.</param>
        public C3dFileParameterSection(List<C3dFileParameterGroup> c3dFileParameters)
        {
            Groups = c3dFileParameters;
        }

        public void AddGroup(
            sbyte nameLength,
            int id,
            string name,
            int pointerNextParameterStruct,
            int descritpionLength,
            long actualDescritpionLength,
            string description,
            bool locked,
            List<C3dFileParameter>? parameters = null
            )
        {
            foreach (C3dFileParameterGroup group in Groups)
            {
                if (group.Name == name.ToUpper())
                {
                    throw new ArgumentException($"A parameter group with the name '{name.ToUpper()}' already exists in section.");
                }
            }

            Groups.Add(new C3dFileParameterGroup
            {
                NameLength = nameLength,
                Id = id,
                Name = name.ToUpper(),
                PointerNextParameterStruct = pointerNextParameterStruct,
                DescriptionLength = descritpionLength,
                ActualDescriptionLength = actualDescritpionLength,
                Description = description,
                Locked = locked,
                Parameters = parameters ?? new List<C3dFileParameter>()
            }
            );
        }
    }
}
