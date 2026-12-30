using SHARP3D.IO.Parameter.Required;
using SHARP3D.Model;
using SHARP3D.Model.Data;
using SHARP3D.Model.Parameter;
using SHARP3D.Parser;
using SHARP3D.Parsing;
using SHARP3D.Serialization;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;


namespace SHARP3D
{
    public class C3d
    {
        public string? FilePath = null;

        public float Rate = 0; // Mocap acquisition frequency
        public float Frames = 0; // Number of point frames, as the analog is dependent on it even if there are no 3d data
        public int MaximumInterpolationGap = 0; // it is in the spec, so we keep it.
        public int AnalogFramePerFrame = 0; // How many analog frame per data frame

        public C3dEventSection Events = new C3dEventSection();

        public C3dParameterSection Parameters = new C3dParameterSection();
        
        public C3dDataSection Data = new C3dDataSection();

        public C3d() { }

        public C3d(string filePath)
        {
            C3dFile c3dFile = new C3dFile(filePath);
            FilePath = c3dFile.Info.FilePath;

            Events.HeaderEvents = c3dFile.Header.Events;

            C3dRequiredPoint requiredParameterPoint = ParameterParser.GetRequiredParameterPoint(c3dFile);
            C3dRequiredAnalog requiredParameterAnalog = ParameterParser.GetRequiredParameterAnalog(c3dFile);
            C3dRequiredForceplate requiredParameterForceplate = ParameterParser.GetRequiredParameterForceplate(c3dFile);

            Rate = requiredParameterPoint.Rate;
            Frames = requiredParameterPoint.Frames;
            MaximumInterpolationGap = c3dFile.Header.MaxFrameIntepolationGap;
            AnalogFramePerFrame = requiredParameterAnalog.AnalogframePerFrame;


            Parameters = new C3dParameterSection(C3dParameterSection.FromC3dFileParameterSection(c3dFile.Parameters));

            // Points
            if (c3dFile.Points.Count != 0)
            {
                Data.Points = DataParser.GetTrajectories(
                    c3dFile.Points,
                    requiredParameterPoint
                    );
            }

            // Analogs
            if (c3dFile.Analogs.Count != 0)
            {
                Data.Analogs = DataParser.GetAnalogs(
                    c3dFile.Analogs,
                    requiredParameterAnalog
                    );
            }

            // Forceplate
            if (requiredParameterForceplate.Used > 0 && Data.Analogs.Count != 0)
            {
                List<int> channelsToDelete = new List<int>();
                (Data.Forceplates, channelsToDelete) = DataParser.GetForceplates(
                    Data.Analogs, 
                    requiredParameterForceplate
                    );
                DeleteAnalogChannels(channelsToDelete);
            }

            // Delete duplicate parameter of managed parameters
            foreach (string groupName in Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.Keys) // Groups
            {
                C3dParameterGroup? group = Parameters.TryGetGroup(groupName);
                if(group is not null)
                {
                    foreach (C3dParameter parameter in group.Parameters)
                    {
                        foreach (string parameterRegex in Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d[groupName]) // Parameters
                        {
                            if (Regex.IsMatch(parameter.Name, parameterRegex))
                            {
                                Parameters.DeleteManagedParameter(group.Name, parameter.Name);
                            }    
                        }
                    }
                }
            }
        }

        public void ChangeAnalogGeneralScale(float generalScale)
        {
            for(int idChannel = 0; idChannel < Data.Analogs.Count; idChannel++)
            {
                Data.Analogs[idChannel].GeneralScale = generalScale;
            }

            for (int idPlate = 0; idPlate < Data.Forceplates.Count; idPlate++)
            {
                for(int idChannel = 0; idChannel < Data.Forceplates[idPlate].Channels.Count; idChannel++)
                {
                    Data.Forceplates[idPlate].Channels[idChannel].GeneralScale = generalScale;
                }
            }
        }

        

        public void AddAnalogChannel(C3dAnalogChannel channelToAdd)
        {
            if (!IsAnalogLabelUnique(channelToAdd.Label))
            {
                throw new ArgumentException($"There is already an analog channel with label {channelToAdd.Label}. Labels must be uniques");
            }
            Data.Analogs.Add(channelToAdd);
        }
        public void DeleteAnalogChannels(int[] channels)
        {
            var toRemove = new HashSet<int>(channels);
            Data.Analogs = Data.Analogs.Where((_, i) => !toRemove.Contains(i)).ToList();
        }

        public void DeleteAnalogChannels(List<int> channels)
        {
            DeleteAnalogChannels(channels.ToArray());
        }

        public void DeleteAnalogChannels(string[] channelLabels)
        {
            ArgumentNullException.ThrowIfNull(channelLabels);

            var wanted = new HashSet<string>(channelLabels, StringComparer.Ordinal);
            var channels = new List<int>();

            for (int i = 0; i < Data.Analogs.Count; i++)
            {
                if (wanted.Contains(Data.Analogs[i].Label))
                    channels.Add(i);
            }

            DeleteAnalogChannels(channels.ToArray());
        }

        public void AddForceplate(C3dForceplate forceplateToAdd)
        {
            foreach (C3dAnalogChannel channel in forceplateToAdd.Channels)
            {
                if (!IsAnalogLabelUnique(channel.Label))
                {
                    throw new ArgumentException($"There is already an analog channel with label {channel.Label}. Labels must be uniques");
                }
                foreach (C3dAnalogChannel channel2 in forceplateToAdd.Channels)
                {
                    if (channel.Label == channel2.Label)
                    {
                        throw new ArgumentException($"There is already an analog channel with label {channel.Label}. Force plate channels Labels must be uniques");
                    }
                }
            }
            Data.Forceplates.Add(forceplateToAdd);

        }

        public void DeleteForceplates(int[] idPlates)
        {
            var toRemove = new HashSet<int>(idPlates);
            Data.Forceplates = Data.Forceplates.Where((_, i) => !toRemove.Contains(i)).ToList();
        }

        public void DeleteForceplates(List<int> idPlates)
        {
            DeleteForceplates(idPlates.ToArray());
        }

        public void AddTrajectory(C3dTrajectory trajectoryToAdd)
        {
            
            if (!IsPointLabelUnique(trajectoryToAdd.Label))
            {
                throw new ArgumentException($"There is already a 3D point trajectory with label {trajectoryToAdd.Label}. Labels must be uniques");
            }

            Data.Points.Add(trajectoryToAdd);
        }

        public void DeleteTrajectories(string[] trajectoriesLabels)
        {
            ArgumentNullException.ThrowIfNull(trajectoriesLabels);

            var wanted = new HashSet<string>(trajectoriesLabels, StringComparer.Ordinal);
            var channels = new List<int>();

            for (int i = 0; i < Data.Points.Count; i++)
            {
                if (wanted.Contains(Data.Points[i].Label))
                    channels.Add(i);
            }

            DeleteTrajectories(channels.ToArray());
        }

        public void DeleteTrajectories(int[] idTrajectories)
        {
            var toRemove = new HashSet<int>(idTrajectories);
            Data.Points = Data.Points.Where((_, i) => !toRemove.Contains(i)).ToList();
        }

        public void DeleteTrajectories(List<int> idTrajectories)
        {
            DeleteTrajectories(idTrajectories.ToArray());
        }


        public void Save(string filePath, string fileName, FileFrameFormat fileFrameFormat = FileFrameFormat.C3D_STANDARD)
        {
            var fs = new FileStream(
                $"{filePath}/{fileName}.c3d",
                FileMode.OpenOrCreate,     // Create if doesn't exist
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.Asynchronous   // Enable async
            );
            fs.Seek(0, SeekOrigin.Begin);

            try 
            {
                C3dEncoder.WriteToBinary(this, fs); 
            }
            finally
            {
                fs.Close();
            }
        }

        private bool IsAnalogLabelUnique(string label)
        {
            for (int idChannel = 0; idChannel < Data.Analogs.Count; idChannel++)
            {
                if (Data.Analogs[idChannel].Label == label)
                {
                    return false;
                }
            }

            for (int idPlate = 0; idPlate < Data.Forceplates.Count; idPlate++)
            {
                for (int idChannel = 0; idChannel < Data.Forceplates[idPlate].Channels.Count; idChannel++)
                {
                    if (Data.Forceplates[idPlate].Channels[idChannel].Label == label)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private bool IsPointLabelUnique(string label)
        {
            for (int idTraj = 0; idTraj < Data.Points.Count; idTraj++)
            {
                if (Data.Points[idTraj].Label == label)
                {
                    return false;
                }
            }
            return true;
        }

        internal float GetScaleFactor()
        {
            float maximumValue = 0f;
            for (int idTraj = 0; idTraj < Data.Points.Count; idTraj++) 
            {
                for(int idPoint = 0; idPoint < Data.Points[idTraj].Data.Count; idPoint++)
                {
                    if (Data.Points[idTraj].Data[idPoint].HasValue)
                    {
                        float maxCoordinate = Math.Max(
                            maximumValue,
                            Math.Max(
                                Math.Abs(
                                    Data.Points[idTraj].Data[idPoint].Value.Coordinate.X),
                                    Math.Max(
                                        Math.Abs(Data.Points[idTraj].Data[idPoint].Value.Coordinate.Y),
                                        Math.Abs(Data.Points[idTraj].Data[idPoint].Value.Coordinate.Z)
                                    )
                                )
                            );
                        if (maxCoordinate > maximumValue)
                        {
                            maximumValue = Math.Abs(maxCoordinate);
                        }
                    }
                }
            }
            return (maximumValue != 0 ? -(maximumValue / 32000f) : -1);
        }
    }
}
