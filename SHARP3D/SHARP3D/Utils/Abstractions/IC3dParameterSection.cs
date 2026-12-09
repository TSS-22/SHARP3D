namespace SHARP3D.Utils.Abstractions
{
    public interface IC3dParameterSection<TGroup, TParam>
        where TGroup : IC3dGroup<TParam>
        where TParam : IC3dParameter
    {
        List<TGroup> Groups { get; }

        public TGroup GetGroup(string name)
        {
            foreach (TGroup group in Groups)
            {
                if (group.Name == name.ToUpper())
                {
                    return group;
                }
            }
            throw new ArgumentException($"Parameter group with name '{name.ToUpper()}' not found in section.");
        }

        public List<TGroup> GetGroups()
        {
            return Groups;
        }

        public int GetGroupIndex(string groupName)
        {
            for (int i = 0; i < Groups.Count; i++)
            {
                if (Groups[i].Name == groupName.ToUpper())
                {
                    return i;
                }
            }
            throw new ArgumentException($"Parameter group with name '{groupName.ToUpper()}' not found in section.");
        }

        public void DeleteGroup(string groupName)
        {
            bool removed = Groups.RemoveAll(p => p.Name == groupName.ToUpper()) > 0;
            if (!removed)
            {
                throw new ArgumentException($"Group '{groupName.ToUpper()}' was not found.");
            }
        }

        public TParam[] GetParameters(string parameterName)
        {
            List<TParam> parametersFound = new List<TParam>();
            foreach (TGroup group in Groups)
            {
                try
                {
                    parametersFound.Add(group.GetParameter(parameterName));
                }
                catch (ArgumentException ex)
                {
                    // No parameter with NAME in GROUP
                }
            }

            if (parametersFound.Count == 0)
            {
                throw new ArgumentException($"No parameter {parameterName.ToUpper()} found in the Parameter Section.");
            }

            return parametersFound.ToArray();
        }

        public TParam GetParameter(string groupName, string parameterName)
        {
            TGroup groupFound = GetGroup(groupName);
            return groupFound.GetParameter(parameterName);
        }

        public (int, int) GetParameterIndex(string groupName, string parameterName)
        {
            int groupIndex = GetGroupIndex(groupName);
            return (groupIndex, Groups[groupIndex].GetParameterIndex(parameterName));
        }


        public void DeleteParameter(string groupName, string parameterName)
        {
            TGroup groupFound = GetGroup(groupName);
            bool removed = groupFound.Parameters.RemoveAll(p => p.Name == parameterName.ToUpper()) > 0;
            if (!removed)
            {
                throw new ArgumentException($"Parameter '{groupName.ToUpper()}:{parameterName.ToUpper()}' was not deleted because it cannot be found.");
            }
        }

        public string DisplayTreeListParameters()
        {
            string parameterTree = "------\nGroups and Parameters:\n------\n";

            foreach (TGroup group in Groups)
            {
                parameterTree = string.Concat(parameterTree, $"{group.Name}:\n");
                foreach (TParam parameter in group.Parameters)
                {
                    parameterTree = string.Concat(parameterTree, $"\t{parameter.Name}\n");
                }
                parameterTree = string.Concat(parameterTree, "------\n");
            }

            return parameterTree;
        }

        public string DisplayTreeListParametersFromGroup(TGroup group)
        {
            string parameters = $"------\n{group.Name}:\n------\n";

            foreach (TParam parameter in group.Parameters)
            {
                parameters = string.Concat(parameters, $"{parameter.Name}\n");
            }
            parameters = string.Concat(parameters, "------\n");

            return parameters;
        }

        public string DisplayTreeListParametersFromGroup(string groupName)
        {
            try
            {
                return DisplayTreeListParametersFromGroup(GetGroup(groupName));
            }
            catch (ArgumentException ex)
            {
                throw;
            }

        }

        public string DisplayTreeListGroups()
        {
            string parameterTree = "------\nGroups:\n------\n";

            foreach (TGroup group in Groups)
            {
                parameterTree = string.Concat(parameterTree, $"{group.Name}\n");
            }
            parameterTree = string.Concat(parameterTree, "------\n");
            return parameterTree;
        }

        public Dictionary<string, string[]> GetTreeListParameterSection()
        {
            Dictionary<string, string[]> parameterTree = new Dictionary<string, string[]>();

            foreach (TGroup group in Groups)
            {
                parameterTree.Add(group.Name, GetTreeListParametersFromGroup(group.Name));
            }

            return parameterTree;
        }

        public string[] GetTreeListParametersFromGroup(TGroup group)
        {
            List<string> parametersNameList = new List<string>();
            foreach (TParam parameter in group.Parameters)
            {
                parametersNameList.Add(parameter.Name);
            }
            return parametersNameList.ToArray();
        }

        public string[] GetTreeListParametersFromGroup(string groupName)
        {
            try
            {
                return GetTreeListParametersFromGroup(GetGroup(groupName));
            }
            catch (ArgumentException ex)
            {
                throw;
            }

        }

        public string[] GetTreeListGroups()
        {
            List<string> groupsNameList = new List<string>();
            foreach (TGroup group in Groups)
            {
                groupsNameList.Add(group.Name);
            }
            return groupsNameList.ToArray();
        }
    }
}
