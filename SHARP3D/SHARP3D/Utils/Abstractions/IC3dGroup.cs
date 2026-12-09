using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;

namespace SHARP3D.Utils.Abstractions
{
    public interface IC3dGroup<TParam> where TParam : IC3dParameter
    {
        public string Name { get; }
        public List<TParam> Parameters { get; }

        public string[] ListParametersName()
        {
            string[] parameterNames = new string[Parameters.Count];
            for (int i = 0; i < Parameters.Count; i++)
            {
                parameterNames[i] = Parameters[i].Name;
            }
            return parameterNames;
        }

        public TParam GetParameter(string name)
        {
            foreach (TParam parameter in Parameters)
            {
                if (parameter.Name == name.ToUpper())
                {
                    return parameter;
                }
            }
            throw new ArgumentException($"Parameter with name '{name.ToUpper()}' not found in group '{Name}'.");
        }

        public int GetParameterIndex(string nameParameter)
        {
            for (int i = 0; i < Parameters.Count; i++)
            {
                if (Parameters[i].Name == nameParameter.ToUpper())
                {
                    return i;
                }
            }
            throw new ArgumentException($"Parameter with name '{nameParameter.ToUpper()}' not found in group '{Name}'.");
        }

        public void DeleteParameter(string parameterName)
        {
            // Check if the parameter as a taken name
            string[] regexParametersList = new string[] { };
            if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(Name, out regexParametersList))
            {
                foreach (string regexParameter in regexParametersList)
                {
                    if (Regex.IsMatch(parameterName, regexParameter))
                    {
                        throw new ArgumentException($"Parameter '{parameterName}' cannot be deleted in group {Name}. See documentation about reserved parameter and how to interact with them.");
                    }
                }
            }
            bool removed = Parameters.RemoveAll(p => p.Name == parameterName.ToUpper()) > 0;
            if (!removed)
            {
                throw new ArgumentException($"Parameter with name '{parameterName.ToUpper()}' not found in group '{Name}'.");
            }
        }

    }
}
