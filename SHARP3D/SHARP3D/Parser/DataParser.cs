using SHARP3D.IO;
using SHARP3D.IO.Data;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Model.Data;
using SHARP3D.Utils.Logic;
using SHARP3D.Utils.Structure;
using System.Numerics;

namespace SHARP3D.Parsing
{
    internal static class DataParser
    {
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

        internal static List<C3dAnalogChannel> GetAnalogs(
            List<float[][]> fileAnalogData,
            C3dFileRequiredAnalog requiredParameters
            )
        {
            List<C3dAnalogChannel> c3dAnalogChannels = new List<C3dAnalogChannel>();
            if (fileAnalogData.Count() != 0)
            {
                for (int idChannel = 0; idChannel < fileAnalogData[0][0].Count(); idChannel++)
                {
                    // Data
                    List<float> dataToAdd = new List<float>();
                    for (int idFrame = 0; idFrame < fileAnalogData.Count(); idFrame++)
                    {
                        for (int idSample = 0; idSample < fileAnalogData[0].Count(); idSample++)
                        {
                            dataToAdd.Add(fileAnalogData[idFrame][idSample][idChannel]);
                        }
                    }
                    // Parameters
                    float scaleToAdd = 1;
                    string descriptionToAdd = $"No description provided for channel {idChannel}.";
                    string labelToAdd = $"Channel {idChannel}";
                    int offsetToAdd = 0;
                    string unitToAdd = "NA";
                    if (requiredParameters != null)
                    {
                        // Scale
                        try
                        {
                            scaleToAdd = requiredParameters.ChannelScale[idChannel];
                        }
                        catch (IndexOutOfRangeException) { }

                        // Description
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(requiredParameters.Descriptions[idChannel]) &&
                                !string.IsNullOrWhiteSpace(requiredParameters.Descriptions[idChannel])
                                )
                            {
                                descriptionToAdd = requiredParameters.Descriptions[idChannel];
                            }
                        }
                        catch (IndexOutOfRangeException) { }

                        // Label
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(requiredParameters.Labels[idChannel]) &&
                                !string.IsNullOrWhiteSpace(requiredParameters.Labels[idChannel])
                                )
                            {
                                labelToAdd = requiredParameters.Labels[idChannel];
                            }

                        }
                        catch (IndexOutOfRangeException) { }

                        // Offset
                        try
                        {
                            offsetToAdd = requiredParameters.Offset[idChannel];
                        }
                        catch (IndexOutOfRangeException) { }

                        // Unit
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(requiredParameters.Units[idChannel]) &&
                                !string.IsNullOrWhiteSpace(requiredParameters.Units[idChannel])
                                )
                            {
                                unitToAdd = requiredParameters.Units[idChannel];
                            }

                        }
                        catch (IndexOutOfRangeException) { }
                    }

                    c3dAnalogChannels.Add(
                        new C3dAnalogChannel(
                            requiredParameters != null ? requiredParameters.Bits : 12,
                            labelToAdd,
                            descriptionToAdd,
                            unitToAdd,
                            requiredParameters != null ? requiredParameters.Rate : fileAnalogData[0].Count() * fileAnalogData[1].Count(),
                            requiredParameters.GeneralScale,
                            scaleToAdd,
                            offsetToAdd,
                            dataToAdd
                        ));
                }
            }
            return c3dAnalogChannels;
        }

        internal static List<C3dForceplate> GetForceplates(
            C3dAnalogChannel[] analogData,
            C3dFileRequiredForceplate requiredParameters
            )
        {
            List<C3dForceplate> c3dForceplates = new List<C3dForceplate>();
            int offsetPlateCalMat = 0;

            if (requiredParameters.Channel.Count() != 0)
            {
                for (int idPlate = 0; idPlate < requiredParameters.Used; idPlate++)
                {
                    C3dForceplate forceplateToAdd = new C3dForceplate();

                    List<C3dAnalogChannel> forceplateData = new List<C3dAnalogChannel>();
                    foreach (int idChannel in requiredParameters.Channel[idPlate])
                    {
                        forceplateData.Add(analogData[idChannel]);
                    }

                    c3dForceplates.Add(
                        new C3dForceplate
                        {
                            CalibrationMatrix = requiredParameters.CalibrationMatrix[idPlate],
                            Corners = requiredParameters.Corners[idPlate],
                            Origin = requiredParameters.Origin[idPlate],
                            Type = requiredParameters.Type[idPlate],
                            Zero = requiredParameters.Zero,
                            Channels = forceplateData
                        });
                }

            }
            return c3dForceplates;
        }

        internal static List<C3dTrajectory> GetTrajectories(
            List<List<C3dFilePoint>> filePointData,
            C3dFileRequiredPoint requiredParameters
            )
        {
            List<C3dTrajectory> c3DPoints = new List<C3dTrajectory>();
            // Check if we actually have point data (for example, not a pure analog file)
            if (filePointData.Count() != 0)
            {
                
                // The file is indexed [Frames][Traj]
                for (int idTraj = 0; idTraj < filePointData[0].Count; idTraj++)
                {
                    List<C3dPoint?> points = new List<C3dPoint?>();

                    // Data
                    // We use the frame count of an actual fram
                    for (int idFrame = 0; idFrame < requiredParameters.Frames; idFrame++)
                    {
                        Vector3 tempCoordinate = new Vector3();
                        float? tempResidual = null;
                        CameraMaskVector tempCameraMask = new CameraMaskVector();

                        // If Point is null there is no point in going further
                        if (filePointData[idFrame][idTraj].Valid)
                        {
                            // Point
                            tempCoordinate.X = filePointData[idFrame][idTraj].Coordinate.X;
                            tempCoordinate.Y = filePointData[idFrame][idTraj].Coordinate.Y;
                            tempCoordinate.Z = filePointData[idFrame][idTraj].Coordinate.Z;

                            // Residual
                            // If Not Raw or Not Valid put null residual
                            // It limit the possibilities for fuck up
                            if (
                                filePointData[idFrame][idTraj].Raw == false
                                || filePointData[idFrame][idTraj].Valid == false)
                            {
                                tempResidual = null;
                            }
                            else
                            {
                                tempResidual = filePointData[idFrame][idTraj].AverageResidual;
                            }

                            //Camera Mask
                            tempCameraMask = new CameraMaskVector
                            {
                                Camera1 = filePointData[idFrame][idTraj].CameraMask.Camera1,
                                Camera2 = filePointData[idFrame][idTraj].CameraMask.Camera2,
                                Camera3 = filePointData[idFrame][idTraj].CameraMask.Camera3,
                                Camera4 = filePointData[idFrame][idTraj].CameraMask.Camera4,
                                Camera5 = filePointData[idFrame][idTraj].CameraMask.Camera5,
                                Camera6 = filePointData[idFrame][idTraj].CameraMask.Camera6,
                                Camera7 = filePointData[idFrame][idTraj].CameraMask.Camera7
                            };
                            points.Add(new C3dPoint
                            {
                                Coordinate = tempCoordinate,
                                Residual = tempResidual,
                                CameraMask = tempCameraMask
                            });
                        }
                        else
                        {
                            points.Add(null);
                        }
                    }

                    // Parameters
                    string labelToAdd = $"Trajectory {idTraj}";
                    string descriptionToAdd = $"No description provided for trajectory {idTraj}.";
                    string unitToAdd = requiredParameters.Units;
                    
                    // Label
                    try
                    {
                        if (
                            !string.IsNullOrEmpty(requiredParameters.Labels[idTraj]) &&
                            !string.IsNullOrWhiteSpace(requiredParameters.Labels[idTraj])
                            )
                        {
                            labelToAdd = requiredParameters.Labels[idTraj];
                        }

                    }
                    catch (IndexOutOfRangeException) { }

                    // Description
                    try
                    {
                        if (
                            !string.IsNullOrEmpty(requiredParameters.Descriptions[idTraj]) &&
                            !string.IsNullOrWhiteSpace(requiredParameters.Descriptions[idTraj])
                            )
                        {
                            descriptionToAdd = requiredParameters.Descriptions[idTraj];
                        }
                    }
                    catch (IndexOutOfRangeException) { }

                    c3DPoints.Add(
                        new C3dTrajectory
                        {
                            Label = labelToAdd,
                            Description = descriptionToAdd,
                            Units = unitToAdd,
                            Data = points
                        });
                }
            }
            return c3DPoints;
        }
    }
}
