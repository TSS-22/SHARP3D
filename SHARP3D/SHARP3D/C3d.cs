using SHARP3D.IO.Header;
using SHARP3D.Model.Data;
using SHARP3D.Model.Parameter;
using SHARP3D.Parsing;
using SHARP3D.Utils.Enum;


namespace SHARP3D
{
    public class C3d
    {
        public string? FilePath = null;

        public float Rate = 0; // Mocap acquisition frequency
        public int Frames = 0;
        public int MaximumInterpolationGap = 0;
        public int AnalogFramePerFrame = 0;

        public C3dFileHeaderEvent[] HeaderEvents = new C3dFileHeaderEvent[] { };

        public C3dParameterSection Parameters = new C3dParameterSection();
        
        public List<C3dTrajectory> Points = new List<C3dTrajectory>();
        public List<C3dAnalogChannel> AnalogChannels = new List<C3dAnalogChannel>();
        public List<C3dForceplate> Forceplates = new List<C3dForceplate>();

        public C3d() { }

        public C3d(string filePath)
        {
            C3dFile c3dFile = C3dFile.LoadFromFile(filePath);
            FilePath = c3dFile.FilePath;

            HeaderEvents = c3dFile.Header.Events;

            Rate = c3dFile.Point.Rate;
            Frames = c3dFile.Point.Frames;
            MaximumInterpolationGap = c3dFile.Header.MaxFrameIntepolationGap;
            AnalogFramePerFrame = c3dFile.Analog.AnalogframePerFrame;


            Parameters = new C3dParameterSection(c3dFile.Parameters);

            // Points
            if (c3dFile.Data.Points.Count != 0)
            {
                Points = DataParser.GetTrajectories(c3dFile.Data.Points, c3dFile.Point);
            }

            // Analogs
            if (c3dFile.Data.Analogs.Count != 0)
            {
                Analogs = DataParser.GetAnalogs(c3dFile.Data.Analogs, c3dFile.Analog);
            }

            // Forceplate
            if (c3dFile.Forceplate.Used > 0 && Analogs.Count != 0)
            {
                Forceplates = DataParser.GetForceplates(Analogs, c3dFile.Forceplate);
            }


            DataParser.CleanForceplateInAnalog(c3dFile.Forceplate.Channel);

            Parameters.DeleteUneededParametersFromFiles();
        }

        private static void DeleteForceplatesInAnalog()
        {
            // FORCE_PLATFORM clean up
            List<int> channelsToDelete = new List<int>();
            foreach (int[] channels in forcePlateChannels)
            {
                foreach (int channel in channels)
                {
                    channelsToDelete.Add(channel);
                }
            }
            DeleteAnalogChannels(channelsToDelete.ToArray());
        }

        public void ChangeGeneralScale(float generalScale)
        {
            foreach (C3dAnalogChannel channel in Data.Analogs)
            {
                for (int i = 0; i < channel.Data.Length; i++)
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
            List<C3dAnalogChannel> newAnalogs = new List<C3dAnalogChannel> { };

            for (int idChannel = 0; idChannel < Analogs.Length; idChannel++)
            {
                if (!channels.Contains(idChannel))
                {
                    newAnalogs.Add(Analogs[idChannel]);
                }
            }
            Analogs = newAnalogs.ToArray();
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
