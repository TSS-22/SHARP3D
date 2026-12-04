using SHARP3D.IO.Data;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Utils.Logic;

namespace SHARP3D.Model.Data
{
    public class C3dData
    {
        public C3dTrajectory[] Points = new C3dTrajectory[] { };
        public C3dAnalogChannel[] Analogs = new C3dAnalogChannel[] { };
        public C3dForceplate[] Forceplates = new C3dForceplate[] { };

        public C3dData() { }
        public C3dData(C3dFile c3dFile)
        {
            // Points
            if (c3dFile.Data.Points.Count != 0)
            {
                Points = GetPointDataFromFile(c3dFile.Data.Points, c3dFile.Point);
            }

            // Analogs
            if (c3dFile.Data.Points.Count != 0)
            {
                Analogs = GetAnalogDataFromFile(c3dFile.Data.Analogs, c3dFile.Analog);
            }

            // Forceplate
            if (c3dFile.Forceplate.Used > 0 && Analogs.Length!= 0)
            {
                Forceplates =  GetForcePlateDataFromFile(Analogs, c3dFile.Forceplate);
            }

            CleanForceplateInAnalog(c3dFile.Forceplate.Channel);
        }


        public (float?[,,], float?[,], bool[,,]) GetAllPointsData()
        {
            List<float?[,]> dataPoints = new List<float?[,]>();
            List<float?[]> dataResidual = new List<float?[]>();
            List<bool[,]> dataMask = new List<bool[,]>();

            foreach (C3dTrajectory trajectory in Points)
            {
                dataPoints.Add(trajectory.Point);
                dataResidual.Add(trajectory.Residual);
                dataMask.Add(trajectory.CameraMask);
            }
            if (dataPoints.Count == 0)
            {
                return (
                    new float?[,,] { },
                    new float?[,] { },
                    new bool[,,] { }
                    );
            }
            else
            {
                return (dataPoints.To3DArray(), dataResidual.To2DArray(), dataMask.To3DArray());
            }
                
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

        
    }
}
