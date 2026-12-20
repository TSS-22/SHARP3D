using SHARP3D.IO;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Model.Data;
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
            List<List<long[]>> fileAnalogData,
            C3dFileRequiredAnalog requiredParameters
            )
        {
            List<C3dAnalogChannel> c3dAnalogChannels = new List<C3dAnalogChannel>();
            if (fileAnalogData.Count() != 0)
            {
                for (int idChannel = 0; idChannel < fileAnalogData[0].Count(); idChannel++)
                {
                    // Data
                    // We use the first channel frame count and the first frame from the first channel sample count to have a consistent numbering,
                    // as is expected by the C3D format. This allow for detection of badly formated data.
                    // Indeed if the total number of sample is wrong, then it will throw an error and we will be warned.
                    // It is punitive but we think it is safer this way, and enforce correct C3D implementation.
                    List<long> data = new List<long>();
                    for (int idFrame = 0; idFrame < fileAnalogData[0].Count(); idFrame++)
                    {
                        for (int idSample = 0; idSample < fileAnalogData[0][0].Count(); idSample++)
                        {
                            data.Add(fileAnalogData[idChannel][idFrame][idSample]);
                        }
                    }
                    // Parameters
                    float scale = 1;
                    string description = $"No description provided for channel {idChannel}.";
                    string label = $"Channel {idChannel}";
                    int offset = 0;
                    string unit = "NA";
                    
                    // Scale
                    if(idChannel < requiredParameters.ChannelScale.Length)
                    {   
                        scale = requiredParameters.ChannelScale[idChannel];
                    }
                    
                    // Description
                    if (
                        idChannel < requiredParameters.Descriptions.Length &&
                        !string.IsNullOrEmpty(requiredParameters.Descriptions[idChannel]) &&
                        !string.IsNullOrWhiteSpace(requiredParameters.Descriptions[idChannel])
                        )
                    {
                        description = requiredParameters.Descriptions[idChannel];
                    }
                    
                    // Label
                    if (
                        idChannel < requiredParameters.Labels.Length &&
                        !string.IsNullOrEmpty(requiredParameters.Labels[idChannel]) &&
                        !string.IsNullOrWhiteSpace(requiredParameters.Labels[idChannel])
                        )
                    {
                        label = requiredParameters.Labels[idChannel];
                    }

                    // Offset
                    if(idChannel < requiredParameters.Offset.Length)
                    {
                        offset = requiredParameters.Offset[idChannel];
                    }

                    // Unit
                    if (
                        idChannel < requiredParameters.Units.Length &&
                        !string.IsNullOrEmpty(requiredParameters.Units[idChannel]) &&
                        !string.IsNullOrWhiteSpace(requiredParameters.Units[idChannel])
                        )
                    {
                        unit = requiredParameters.Units[idChannel];
                    }

                    c3dAnalogChannels.Add(
                        new C3dAnalogChannel
                        {
                            Bits = requiredParameters.Bits,
                            Label = label,
                            Description = description,
                            Units = unit,
                            Rate = requiredParameters.Rate,
                            GeneralScale = requiredParameters.GeneralScale,
                            Scale = scale,
                            Offset = offset,
                            Data = data
                        });
                }
            }
            return c3dAnalogChannels;
        }

        internal static List<C3dForceplate> GetForceplates(
            List<C3dAnalogChannel> analogData,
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
                // The C3dFile is indexed [Frames][Traj]
                for (int idTraj = 0; idTraj < filePointData[0].Count; idTraj++)
                {
                    List<C3dPoint?> points = new List<C3dPoint?>();
                    // Data
                    // We use the frame count of an actual frame
                    for (int idFrame = 0; idFrame < requiredParameters.Frames; idFrame++)
                    {
                        Vector3 tempCoordinate = new Vector3();
                        float? tempResidual = null;
                        CameraMaskVector tempCameraMask = new CameraMaskVector();

                        // If Point is null there is no point in going further
                        if (filePointData[idTraj][idFrame].Valid)
                        {
                            // Point
                            tempCoordinate.X = filePointData[idTraj][idFrame].Coordinate.X;
                            tempCoordinate.Y = filePointData[idTraj][idFrame].Coordinate.Y;
                            tempCoordinate.Z = filePointData[idTraj][idFrame].Coordinate.Z;

                            // Residual
                            // If Not Raw or Not Valid put null residual
                            // It limit the possibilities for fuck up
                            if (
                                filePointData[idTraj][idFrame].Raw == false
                                || filePointData[idTraj][idFrame].Valid == false)
                            {
                                tempResidual = null;
                            }
                            else
                            {
                                tempResidual = filePointData[idTraj][idFrame].AverageResidual;
                            }

                            //Camera Mask
                            tempCameraMask = new CameraMaskVector
                            {
                                Camera1 = filePointData[idTraj][idFrame].CameraMask.Camera1,
                                Camera2 = filePointData[idTraj][idFrame].CameraMask.Camera2,
                                Camera3 = filePointData[idTraj][idFrame].CameraMask.Camera3,
                                Camera4 = filePointData[idTraj][idFrame].CameraMask.Camera4,
                                Camera5 = filePointData[idTraj][idFrame].CameraMask.Camera5,
                                Camera6 = filePointData[idTraj][idFrame].CameraMask.Camera6,
                                Camera7 = filePointData[idTraj][idFrame].CameraMask.Camera7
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
                    if (
                        idTraj < requiredParameters.Labels.Length &&
                        !string.IsNullOrWhiteSpace(requiredParameters.Labels[idTraj]) &&
                        !string.IsNullOrEmpty(requiredParameters.Descriptions[idTraj])

                        )
                    {
                        labelToAdd = requiredParameters.Labels[idTraj];
                    }

                    // Description
                    if (
                        idTraj < requiredParameters.Descriptions.Length &&
                        !string.IsNullOrEmpty(requiredParameters.Descriptions[idTraj]) &&
                        !string.IsNullOrWhiteSpace(requiredParameters.Descriptions[idTraj])
                        )
                    {
                        descriptionToAdd = requiredParameters.Descriptions[idTraj];
                    }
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
