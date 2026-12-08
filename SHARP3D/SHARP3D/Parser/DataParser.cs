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
        internal static List<C3dAnalogChannel> GetAnalogs(
            List<float[][]> fileAnalogData,
            C3dFileParameterAnalog requiredParameters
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
                    if (fileParameterAnalog != null)
                    {
                        // Scale
                        try
                        {
                            scaleToAdd = fileParameterAnalog.ChannelScale[idChannel];
                        }
                        catch (IndexOutOfRangeException) { }

                        // Description
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(fileParameterAnalog.Descriptions[idChannel]) &&
                                !string.IsNullOrWhiteSpace(fileParameterAnalog.Descriptions[idChannel])
                                )
                            {
                                descriptionToAdd = fileParameterAnalog.Descriptions[idChannel];
                            }
                        }
                        catch (IndexOutOfRangeException) { }

                        // Label
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(fileParameterAnalog.Labels[idChannel]) &&
                                !string.IsNullOrWhiteSpace(fileParameterAnalog.Labels[idChannel])
                                )
                            {
                                labelToAdd = fileParameterAnalog.Labels[idChannel];
                            }

                        }
                        catch (IndexOutOfRangeException) { }

                        // Offset
                        try
                        {
                            offsetToAdd = fileParameterAnalog.Offset[idChannel];
                        }
                        catch (IndexOutOfRangeException) { }

                        // Unit
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(fileParameterAnalog.Units[idChannel]) &&
                                !string.IsNullOrWhiteSpace(fileParameterAnalog.Units[idChannel])
                                )
                            {
                                unitToAdd = fileParameterAnalog.Units[idChannel];
                            }

                        }
                        catch (IndexOutOfRangeException) { }
                    }

                    c3dAnalogChannels.Add(
                        new C3dAnalogChannel(
                            fileParameterAnalog != null ? fileParameterAnalog.Bits : 12,
                            scaleToAdd,
                            descriptionToAdd,
                            labelToAdd,
                            offsetToAdd,
                            fileParameterAnalog != null ? fileParameterAnalog.Rate : fileAnalogData[0].Count() * fileAnalogData[1].Count(),
                            unitToAdd,
                            dataToAdd.ToArray()
                        ));
                }
            }
            return c3dAnalogChannels;
        }

        internal static List<C3dForceplate> GetForceplates(
            C3dAnalogChannel[] analogData,
            C3dFileParameterForceplate requiredParameters
            )
        {
            List<C3dForceplate> c3dForceplates = new List<C3dForceplate>();
            int offsetPlateCalMat = 0;

            if (fileParameterForceplate.Channel.Count() != 0)
            {
                for (int idPlate = 0; idPlate < fileParameterForceplate.Used; idPlate++)
                {
                    C3dForceplate forceplateToAdd = new C3dForceplate();

                    List<C3dAnalogChannel> forceplateData = new List<C3dAnalogChannel>();
                    foreach (int idChannel in fileParameterForceplate.Channel[idPlate])
                    {
                        forceplateData.Add(analogData[idChannel]);
                    }

                    c3dForceplates.Add(
                        new C3dForceplate
                        {
                            CalibrationMatrix = fileParameterForceplate.CalibrationMatrix[idPlate],
                            Corners = fileParameterForceplate.Corners[idPlate],
                            Origin = fileParameterForceplate.Origin[idPlate],
                            Type = fileParameterForceplate.Type[idPlate],
                            Zero = fileParameterForceplate.Zero,
                            Channels = forceplateData
                        });
                }

            }
            return c3dForceplates;
        }

        internal static List<C3dTrajectory> GetTrajectories(
            List<C3dFileDataPoint[]> filePointData,
            C3dFileParameterPoint requiredParameters
            )
        {
            List<C3dTrajectory> c3DPoints = new List<C3dTrajectory>();
            // Check if we actually have point data (for example, not a pure analog file)
            if (filePointData.Count() != 0)
            {
                
                // The file is indexed [Frames][Traj]
                for (int idTraj = 0; idTraj < filePointData[0].Length; idTraj++)
                {
                    List<C3dPoint?> points = new List<C3dPoint?>();

                    // Data
                    // We use the frame count of an actual fram
                    for (int idFrame = 0; idFrame < filePointData.Count; idFrame++)
                    {
                        Vector3 tempCoordinate = new Vector3();
                        float? tempResidual = null;
                        CameraMaskVector tempCameraMask = new CameraMaskVector();

                        // If Point is null there is no point in going further
                        if (filePointData[idFrame][idTraj].Valid)
                        {
                            // Point
                            tempCoordinate.X = filePointData[idFrame][idTraj].Point[0];
                            tempCoordinate.Y = filePointData[idFrame][idTraj].Point[1];
                            tempCoordinate.Z = filePointData[idFrame][idTraj].Point[2];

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
                                Camera1 = filePointData[idFrame][idTraj].CameraMask[0],
                                Camera2 = filePointData[idFrame][idTraj].CameraMask[1],
                                Camera3 = filePointData[idFrame][idTraj].CameraMask[2],
                                Camera4 = filePointData[idFrame][idTraj].CameraMask[3],
                                Camera5 = filePointData[idFrame][idTraj].CameraMask[4],
                                Camera6 = filePointData[idFrame][idTraj].CameraMask[5],
                                Camera7 = filePointData[idFrame][idTraj].CameraMask[6]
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
