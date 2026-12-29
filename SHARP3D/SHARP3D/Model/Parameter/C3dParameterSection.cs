using SHARP3D.IO.Parameter;
using SHARP3D.Utils.Abstractions;

namespace SHARP3D.Model.Parameter
{
    public class C3dParameterSection: C3dParameterSectionBase<C3dParameterGroup, C3dParameter>
    {        
        public C3dParameterSection(): base() { }

        public C3dParameterSection(List<C3dParameterGroup> groups) : base(groups) { }

        public static List<C3dParameterGroup> FromC3dFileParameterSection(C3dFileParameterSection c3dFileParameterSection)
        {
            List<C3dParameterGroup> groups = new List<C3dParameterGroup>();
            foreach (C3dFileParameterGroup fileGroup in c3dFileParameterSection.Groups)
            {
                groups.Add(C3dParameterGroup.FromC3dFileGroup(fileGroup));
            }

            return groups;
        }

        public void AddGroup(string name, string description, List<C3dParameter>? parameters = null, bool locked = false)
        {
            foreach (C3dParameterGroup group in Groups)
            {
                if (group.Name == name.ToUpper())
                {
                    throw new ArgumentException($"A parameter group with the name '{name.ToUpper()}' already exists in section.");
                }
            }

            Groups.Add(new C3dParameterGroup { Name = name, Description = description, Parameters = parameters, Locked = locked });
        }
    }
}
