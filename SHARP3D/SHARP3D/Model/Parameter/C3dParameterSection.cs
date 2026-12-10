using SHARP3D.IO.Parameter.General;
using SHARP3D.Utils.Abstractions;
using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;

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

        public C3dParameterSection(List<C3dFileParameterGroup> fileGroups)
        {
            List<C3dParameterGroup> groups = new List<C3dParameterGroup>();
            foreach (C3dFileParameterGroup fileGroup in fileGroups)
            {
                groups.Add(new C3dParameterGroup(fileGroup));
            }

            Groups = groups;
        }

        internal void DeleteUneededParametersFromFiles()
        {
            List<C3dParameterGroup> newGroups = new List<C3dParameterGroup>();
            for(int idGroup = 0; idGroup<Groups.Count; idGroup++)
            {
                string[] regexParametersList = new string[] { };
                if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(Groups[idGroup].Name, out regexParametersList))
                {
                    List<C3dParameter> newParameters = new List<C3dParameter>();
                    for(int idParameter = 0; idParameter < Groups[idGroup].Parameters.Count; idParameter++)
                    {
                        bool toKeep = true;
                        foreach(string regexParameter in regexParametersList)
                        {
                            if (Regex.IsMatch(Groups[idGroup].Parameters[idParameter].Name, regexParameter))
                            {
                                toKeep = false;
                                break;
                            }
                        }
                        if (toKeep)
                        {
                            newParameters.Add(Groups[idGroup].Parameters[idParameter]);
                        }
                    }
                    Groups[idGroup].Parameters = newParameters;
                }   
            }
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
