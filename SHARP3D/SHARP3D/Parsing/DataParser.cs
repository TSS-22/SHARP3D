using SHARP3D.IO.Data;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Model.Data;
using SHARP3D.Utils.Logic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SHARP3D.Parsing
{
    public static class DataParser
    {
        internal static C3dTrajectory[] GetPointDataFromFile(
            List<C3dFileDataPoint[]> filePointData,
            C3dFileParameterPoint? fileParameterPoint = null
            )
        {
            List<C3dTrajectory> c3DPoints = new List<C3dTrajectory>();
            if (filePointData.Count() != 0)
            {
                for (int idTraj = 0; idTraj < filePointData[0].Length; idTraj++)
                {
                    List<float?[]> points = new List<float?[]>();
                    List<float?> residuals = new List<float?>();
                    List<bool[]> cameramasks = new List<bool[]>();

                    // Data
                    for (int idFrame = 0; idFrame < filePointData.Count; idFrame++)
                    {
                        // Point
                        List<float?> pointValues = new List<float?>();
                        foreach (float filePointValue in filePointData[idFrame][idTraj].Point)
                        {
                            pointValues.Add(filePointData[idFrame][idTraj].Valid ? filePointValue : null);
                        }
                        points.Add(pointValues.ToArray());

                        // Residual
                        // If Not Raw or Not Valid put null residual
                        // It limit the possibilities for fuck up
                        if (
                            filePointData[idFrame][idTraj].Raw == false
                            || filePointData[idFrame][idTraj].Valid == false)
                        {
                            residuals.Add(null);
                        }
                        else
                        {
                            residuals.Add(filePointData[idFrame][idTraj].AverageResidual);
                        }

                        //Camera Mask
                        cameramasks.Add(filePointData[idFrame][idTraj].CameraMask);

                    }

                    // Parameters
                    string labelToAdd = $"Trajectory {idTraj}";
                    string descriptionToAdd = $"No description provided for trajectory {idTraj}.";
                    if (fileParameterPoint != null)
                    {
                        // Label
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(fileParameterPoint.Labels[idTraj]) &&
                                !string.IsNullOrWhiteSpace(fileParameterPoint.Labels[idTraj])
                                )
                            {
                                labelToAdd = fileParameterPoint.Labels[idTraj];
                            }

                        }
                        catch (IndexOutOfRangeException) { }

                        // Description
                        try
                        {
                            if (
                                !string.IsNullOrEmpty(fileParameterPoint.Descriptions[idTraj]) &&
                                !string.IsNullOrWhiteSpace(fileParameterPoint.Descriptions[idTraj])
                                )
                            {
                                descriptionToAdd = fileParameterPoint.Descriptions[idTraj];
                            }
                        }
                        catch (IndexOutOfRangeException) { }
                    }

                    c3DPoints.Add(
                        new C3dTrajectory
                        {
                            Label = labelToAdd,
                            Description = descriptionToAdd,
                            Point = points.To2DArray(),
                            Residual = residuals.ToArray(),
                            CameraMask = cameramasks.To2DArray()
                        });
                }
            }
            return c3DPoints.ToArray();
        }

        internal static C3dAnalogChannel[] GetAnalogDataFromFile(
            List<float[][]> fileAnalogData,
            C3dFileParameterAnalog? fileParameterAnalog = null
            )
        {
            if (fileParameterAnalog.Used == 0)
            {
                return new C3dAnalogChannel[] { };
            }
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
            return c3dAnalogChannels.ToArray();
        }

        internal static C3dForceplate[] GetForcePlateDataFromFile(
            C3dAnalogChannel[] analogData,
            C3dFileParameterForceplate fileParameterForceplate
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
                            Channels = forceplateData.ToArray()
                        });
                }

            }
            return c3dForceplates.ToArray();
        }

        // Should be delete
        public static void CleanForceplateInAnalog(int[][] forcePlateChannels)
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
    }
}
