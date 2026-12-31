using System.Text;

namespace SHARP3D.Utils.Abstractions
{
    public abstract class C3dParameterSectionBase<TGroup, TParam>
        where TGroup : C3dGroupBase<TParam>
        where TParam : C3dParameterBase
    {
        public List<TGroup> Groups { get; private set; } = new List<TGroup>();

        protected C3dParameterSectionBase() { }
        protected C3dParameterSectionBase(List<TGroup> groups)
        {
            Groups = groups;
        }

        // ---------- Primitives: null = "not found". No exceptions. ----------

        public TGroup? TryGetGroup(string name)
        {
            return Groups.FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public int? TryGetGroupIndex(string name)
        {
            for (int i = 0; i < Groups.Count; i++)
                if (string.Equals(Groups[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            return null;
        }

        public TParam? TryGetParameter(string groupName, string parameterName)
        {
            return TryGetGroup(groupName)?.TryGetParameter(parameterName);
        }

        public List<TParam> TryFindParameters(string parameterName)
        {
            return Groups.Select(g => g.TryGetParameter(parameterName))
                  .Where(p => p != null)
                  .ToList();
        }

        // ---------- Throwing wrappers: the only places that decide "absence is an error" ----------

        public TGroup GetGroup(string name)
        {
            return TryGetGroup(name)
            ?? throw new ArgumentException($"Parameter group '{name}' not found in section.");
        }

        public int GetGroupIndex(string name)
        {
            return TryGetGroupIndex(name)
            ?? throw new ArgumentException($"Parameter group '{name}' not found in section.");
        }

        public TParam GetParameter(string groupName, string parameterName)
        {
            return TryGetParameter(groupName, parameterName)
            ?? throw new ArgumentException($"Parameter '{groupName}:{parameterName}' not found in section.");
        }

        public TParam[] GetParameters(string parameterName)
        {
            return TryFindParameters(parameterName) is { Count: > 0 } found
                ? found.ToArray()
                : throw new ArgumentException($"No parameter '{parameterName}' found in the parameter section.");
        }

        public (int, int) GetParameterIndex(string groupName, string parameterName)
        {
            int groupIndex = GetGroupIndex(groupName);
            return (groupIndex, Groups[groupIndex].GetParameterIndex(parameterName));
        }

        // ---------- Mutations: keep throwing, but build on the primitives ----------

        public void DeleteGroup(string name)
        {
            var group = TryGetGroup(name);
            if (group == null || !Groups.Remove(group))
                throw new ArgumentException($"Group '{name}' was not found.");
        }

        public void DeleteParameter(string groupName, string parameterName)
        {
            var group = TryGetGroup(groupName);
            if (group == null || !group.TryDeleteParameter(parameterName))
                throw new ArgumentException($"Parameter '{groupName}:{parameterName}' not found.");
        }

        internal void DeleteManagedParameter(string groupName, string parameterName)
        {
            var group = TryGetGroup(groupName);
            if (group != null) {
                bool success = !group.TryDeleteManagedParameter(parameterName);
            }
        }

        // ---------- Display/tree helpers ----------

        public string DisplayTreeListParameters()
        {
            var sb = new StringBuilder("------\nGroups and Parameters:\n------\n");
            foreach (var group in Groups)
            {
                sb.Append(group.Name).Append(":\n");
                foreach (var p in group.Parameters)
                    sb.Append('\t').Append(p.Name).Append('\n');
                sb.Append("------\n");
            }
            return sb.ToString();
        }

        public string DisplayTreeListParametersFromGroup(TGroup group)
        {
            var sb = new StringBuilder($"------\n{group.Name}:\n------\n");
            foreach (var p in group.Parameters)
                sb.Append(p.Name).Append('\n');
            sb.Append("------\n");
            return sb.ToString();
        }

        public string DisplayTreeListParametersFromGroup(string groupName)
        {
            return DisplayTreeListParametersFromGroup(GetGroup(groupName));
        }

        public string DisplayTreeListGroups()
        {
            return new StringBuilder("------\nGroups:\n------\n")
                .AppendJoin('\n', Groups.Select(g => g.Name))
                .Append("\n------")
                .ToString();
        }

        public Dictionary<string, string[]> GetTreeListParameterSection()
        {
            return Groups.ToDictionary(g => g.Name, g => g.Parameters.Select(p => p.Name).ToArray());
        }

        public string[] GetTreeListParametersFromGroup(TGroup group)
        {
            return group.Parameters.Select(p => p.Name).ToArray();
        }

        public string[] GetTreeListParametersFromGroup(string groupName)
        {
            return GetTreeListParametersFromGroup(GetGroup(groupName));
        }

        public string[] GetTreeListGroups()
        {
            return Groups.Select(g => g.Name).ToArray();
        }
    }
}
