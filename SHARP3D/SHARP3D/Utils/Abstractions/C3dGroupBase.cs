using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SHARP3D.Utils.Abstractions
{
    public abstract class C3dGroupBase<TParam> where TParam : C3dParameterBase
    {
        public string Name { get; }
        public List<TParam> Parameters { get; }

        // ---------- Primitives: null/false = "not found". No exceptions. ----------

        public TParam? TryGetParameter(string name) =>
            Parameters.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

        public int? TryGetParameterIndex(string name)
        {
            for (int i = 0; i < Parameters.Count; i++)
                if (string.Equals(Parameters[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            return null;
        }

        // True on success, false if not found. Note: still throws for reserved
        // parameters — that's not "absence", that's a forbidden operation.
        public bool TryDeleteParameter(string name)
        {
            AssertNotReserved(name);
            return Parameters.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        internal bool TryDeleteManagedParameter(string name)
        {
            return Parameters.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        // ---------- Throwing wrappers ----------

        public TParam GetParameter(string name) =>
            TryGetParameter(name)
            ?? throw new ArgumentException($"Parameter '{name}' not found in group '{Name}'.");

        public int GetParameterIndex(string name) =>
            TryGetParameterIndex(name)
            ?? throw new ArgumentException($"Parameter '{name}' not found in group '{Name}'.");

        public void DeleteParameter(string name)
        {
            AssertNotReserved(name);
            if (TryGetParameter(name) is null || !TryDeleteParameter(name))
                throw new ArgumentException($"Parameter '{name}' not found in group '{Name}'.");
        }

        // ---------- Misc ----------

        public string[] ListParametersName() =>
            Parameters.Select(p => p.Name).ToArray();

        // Reserved parameters are protected per group; deleting them is a
        // programming/usage error, so it stays an exception.
        private void AssertNotReserved(string parameterName)
        {
            if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(
                    Name, out string[]? reservedPatterns))
            {
                foreach (string pattern in reservedPatterns)
                {
                    if (Regex.IsMatch(parameterName, pattern))
                        throw new ArgumentException(
                            $"Parameter '{parameterName}' cannot be deleted from group '{Name}': it is reserved. " +
                            "See the documentation about reserved parameters and how to interact with them.");
                }
            }
        }
    }
}