using SHARP3D.IO.Parameter.Required;
using SHARP3D.Model;
using SHARP3D.Model.Data;
using SHARP3D.Model.Parameter;
using SHARP3D.Parser;
using SHARP3D.Parsing;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using System.Text.RegularExpressions;


namespace SHARP3D
{
    public class C3d
    {
        public string? FilePath = null;

        public float Rate = 0; // Mocap acquisition frequency
        public int Frames = 0; // Number of point frames, as the analog is dependent on it even if there are no 3d data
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
            Frames = c3dFile.Points.Count > 0 ? c3dFile.Points[0].Count : c3dFile.GetNumberOfFrame();
            MaximumInterpolationGap = c3dFile.Header.MaxFrameIntepolationGap;
            AnalogFramePerFrame = c3dFile.ComputeAnalogframesPerFrame(
                Rate,
                Parameters.TryGetParameter("analog", "rate")?.Data?.GetValue(0) as float? ?? 0.0f
                );


            Parameters = new C3dParameterSection(c3dFile.Parameters);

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
            foreach (C3dAnalogChannel channel in Data.Analogs)
            {
                for (int i = 0; i < channel.Data.Count; i++)
                {
                    channel.Data[i] = channel.Data[i] / Required.Analog.GeneralScale * generalScale;
                }
            }

            for (int idPlate = 0; idPlate < Data.Forceplates.Length; idPlate++)
            {
                foreach (C3dAnalogChannel channel in Data.Forceplates[idPlate].Channels)
                {
                    for (int i = 0; i < channel.Data.Length; i++)
                    {
                        channel.Data[i] = channel.Data[i] / Required.Analog.GeneralScale * generalScale;
                    }
                }
            }

            Required.Analog.GeneralScale = generalScale;
        }

        public void AddAnalogChannel(C3dAnalogChannel channelToAdd)
        {
            foreach (C3dAnalogChannel channel in Analogs)
            {
                if (channel.Label == channelToAdd.Label)
                {
                    throw new ArgumentException($"There is already an analog channel with label {channelToAdd.Label}. Labels must be uniques");
                }
            }
            List<C3dAnalogChannel> analogChannels = Analogs.ToList();
            analogChannels.Add(channelToAdd);
            Analogs = analogChannels.ToArray();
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
            List<int> channels = new List<int>();

            for (int idChannel = 0; idChannel < Analogs.Length; idChannel++)
            {
                foreach (string label in channelLabels)
                {
                    if (Analogs[idChannel].Label == label)
                    {
                        channels.Add(idChannel);
                        continue;
                    }
                }
            }

            DeleteAnalogChannels(channels.ToArray());
        }

        public void AddForceplate(C3dForceplate forceplateToAdd)
        {
            foreach (C3dAnalogChannel channel in forceplateToAdd.Channels)
            {
                foreach (C3dAnalogChannel channel2 in forceplateToAdd.Channels)
                {
                    if (channel.Label == channel2.Label)
                    {
                        throw new ArgumentException($"There is already an analog channel with label {channel.Label}. Force plate channels Labels must be uniques");
                    }
                }
            }
            List<C3dForceplate> forceplates = Forceplates.ToList();
            forceplates.Add(forceplateToAdd);
            Forceplates = forceplates.ToArray();
        }

        public void DeleteForceplates(int[] idPlates)
        {
            List<C3dForceplate> newForceplate = new List<C3dForceplate> { };

            for (int idPlate = 0; idPlate < Forceplates.Length; idPlate++)
            {
                if (!idPlates.Contains(idPlate))
                {
                    newForceplate.Add(Forceplates[idPlate]);
                }
            }
            Forceplates = newForceplate.ToArray();
        }

        public void AddTrajectory(C3dTrajectory trajectoryToAdd)
        {
            foreach (C3dTrajectory trajectory in Points)
            {
                if (trajectory.Label == trajectoryToAdd.Label)
                {
                    throw new ArgumentException($"There is already a 3D point trajectory with label {trajectory.Label}. Labels must be uniques");
                }
            }
            List<C3dTrajectory> points = Points.ToList();
            points.Add(trajectoryToAdd);
            Points = points.ToArray();
        }

        public void DeleteTrajectories(string[] trajectoriesLabels)
        {
            List<int> trajectories = new List<int>();

            for (int idTraj = 0; idTraj < Points.Length; idTraj++)
            {
                foreach (string label in trajectoriesLabels)
                {
                    if (Points[idTraj].Label == label)
                    {
                        trajectories.Add(idTraj);
                        continue;
                    }
                }
            }

            DeleteTrajectories(trajectories.ToArray());
        }

        public void DeleteTrajectories(int[] trajectories)
        {
            List<C3dTrajectory> newPoints = new List<C3dTrajectory> { };

            for (int idTraj = 0; idTraj < Points.Length; idTraj++)
            {
                if (!trajectories.Contains(idTraj))
                {
                    newPoints.Add(Points[idTraj]);
                }
            }
            Points = newPoints.ToArray();
        }

        // TODO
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
                
            }
            finally
            {
                fs.Close();
            }
        }
    }
}
