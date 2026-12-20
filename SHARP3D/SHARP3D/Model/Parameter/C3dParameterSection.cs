using SHARP3D.IO.Parameter.General;
using SHARP3D.Utils.Abstractions;

namespace SHARP3D.Model.Parameter
{
    public class C3dParameterSection: C3dParameterSectionBase<C3dParameterGroup, C3dParameter>
    {
        public List<C3dParameterGroup> Groups { get; private set; } = new List<C3dParameterGroup> { };
        
        public C3dParameterSection() { }

        public C3dParameterSection(List<C3dParameterGroup> parameterGroups)
        {
            Groups = parameterGroups;
        }

        public C3dParameterSection(C3dFileParameterSection fileParameter)
        {
            List<C3dParameterGroup> groups = new List<C3dParameterGroup>();
            foreach (C3dFileParameterGroup fileGroup in fileParameter.Groups)
            {
                groups.Add(new C3dParameterGroup(fileGroup));
            }

            Groups = groups;
        }

        

        public void AddGroup(string name, string description, List<C3dParameter>? parameters = null)
        {
            foreach (C3dParameterGroup group in Groups)
            {
                if (group.Name == name.ToUpper())
                {
                    throw new ArgumentException($"A parameter group with the name '{name.ToUpper()}' already exists in section.");
                }
            }

            Groups.Add(new C3dParameterGroup(name, description, parameters));
        }
    }
}
