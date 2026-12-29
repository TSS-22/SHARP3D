using SHARP3D.IO.Parameter;
using SHARP3D.Utils.Abstractions;
using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;

namespace SHARP3D.Model.Parameter
{
    public class C3dParameterGroup: C3dGroupBase<C3dParameter>
    {

        public C3dParameterGroup(): base() { } 

        public C3dParameterGroup(string name, string description, List<C3dParameter>? parameters = null, bool locked= false) 
            : base(name, description, parameters, locked) { }

        // TODO: Unclean
        public static C3dParameterGroup FromC3dFileGroup(C3dFileParameterGroup c3dFileGroup)
        {
            C3dParameterGroup c3dGroup = new C3dParameterGroup(
                c3dFileGroup.Name, 
                c3dFileGroup.Description, 
                new List<C3dParameter>(),
                c3dFileGroup.Locked
                );
            foreach (C3dFileParameter parameter in c3dFileGroup.Parameters)
            {
                c3dGroup.AddParameter(parameter);
            }
            return c3dGroup;
        }

        public void AddParameter(C3dFileParameter fileParameter)
        {
            if (Parameters.Any(p => p.Name == fileParameter.Name.ToUpper()))
            {
                throw new ArgumentException($"A parameter with the name '{fileParameter.Name}' already exists in group '{Name}'.");
            }
            // Check if the parameter as a taken name
            string[] regexParametersList = new string[] { };
            if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(Name, out regexParametersList))
            {
                foreach (string regexParameter in regexParametersList)
                {
                    if (Regex.IsMatch(fileParameter.Name, regexParameter))
                    {
                        throw new ArgumentException($"Parameter '{fileParameter.Name}' cannot be created in group {Name}. See documentation about reserved parameter and how to interact with them.");
                    }
                }
            }
            Parameters.Add(new C3dParameter(Name, fileParameter));
        }

        public void AddParameter(string parameterName, Array data, string description = "No Description provided.", bool locked = false, bool isFortranOrdered = false)
        {
            if (Parameters.Any(p => p.Name == parameterName.ToUpper()))
            {
                throw new ArgumentException($"A parameter with the name '{parameterName}' already exists in group '{Name}'.");
            }
            // Check if the parameter as a taken name
            string[] regexParametersList = new string[] { };
            if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(Name, out regexParametersList))
            {
                foreach (string regexParameter in regexParametersList)
                {
                    if (Regex.IsMatch(parameterName, regexParameter))
                    {
                        throw new ArgumentException($"Parameter '{parameterName}' cannot be created in group {Name}. See documentation about reserved parameter and how to interact with them.");
                    }
                }
            }

            Parameters.Add(new C3dParameter(Name, parameterName, data, description, locked, isFortranOrdered));
        }

    }
}
