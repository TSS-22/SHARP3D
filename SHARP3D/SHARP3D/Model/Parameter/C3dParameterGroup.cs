using SHARP3D.IO.Parameter.General;
using SHARP3D.Utils.Abstractions;
using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;

namespace SHARP3D.Model.Parameter
{
    public class C3dParameterGroup: C3dGroupBase<C3dParameter>
    {
        private string _name = "UNKNOWN"; 
        public string Name
        {
            get => _name; // Getter
            set
            {
                // Custom logic in the setter
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Parameter name cannot be null or whitespace.");
                }
                _name = value.ToUpper(); // Update the backing field
            }
        }

        public string Description { get; set; } = "No Description provided.";
        public List<C3dParameter> Parameters { get; set; } = new List<C3dParameter> { };
        public bool Locked { get; set; } = false;

        public C3dParameterGroup(string name, string description, List<C3dParameter>? parameters = null, bool locked= false)
        {
            Name = name.ToUpper();
            Description = description;
            if(parameters != null)
            {
                Parameters = parameters;
            }
        }

        public C3dParameterGroup(C3dFileParameterGroup group)
        {
            Name = group.Name.ToUpper();
            Description = group.Description;
            Locked = group.Locked;
            foreach (C3dFileParameter parameter in group.Parameters)
            {
                try
                {
                    AddParameter(parameter);
                }
                catch (ArgumentException) { }
            }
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
