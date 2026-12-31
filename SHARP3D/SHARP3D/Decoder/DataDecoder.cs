using SHARP3D.IO;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using SHARP3D.Utils.Structure;
using System.Numerics;

namespace SHARP3D.Decoder
{

    internal static class DataDecoder
    {

        internal static (List<List<C3dFilePoint>>, List<List<long[]>>) FromFileStream(
            FileStream c3dStream,
            ProcessorType processor,
            C3dParameterDataType dataType,
            int pointerToDataSection,
            float framesNumber,
            int usedTrajectory,
            int usedAnalog,
            float pointScale,
            int analogFramePerFrame,
            AnalogFormatFlag analogFormat
            ) 
        {
            // TODO: Add the check for AnalogSamplePerFrame, total number of analog sample must be a mutliple of this. In the way the c3d file is done there is a better way to check for that I think
            // At the moment it is working good. Maybe it can help with some of the file that can't be recovered at the moment. This is not a priority
            c3dStream.Seek(pointerToDataSection, SeekOrigin.Begin);
            
            List<List<C3dFilePoint>> points = new List<List<C3dFilePoint>>();
            if(usedTrajectory > 0)
            {
                for (int idTraj = 0; idTraj < usedTrajectory; idTraj++)
                {
                    points.Add(new List<C3dFilePoint>());
                }
            }
            
            List<List<long[]>> analogs = new List<List<long[]>>();
            if (usedAnalog > 0)
            {
                for (int idAnalog = 0; idAnalog < usedAnalog; idAnalog++)
                {
                    analogs.Add(new List<long[]>());
                }
            }
            
            if(
                dataType == C3dParameterDataType.INT16 ||
                dataType == C3dParameterDataType.FLOAT32
                )
            {
                for (int i = 0; i < framesNumber; i++)
                {
                    try
                    {
                        (List<C3dFilePoint> PointFrame, List<long[]> AnalogFrame) frame;
                        
                        frame = ReadDataFrame(
                            c3dStream,
                            usedTrajectory,
                            pointScale,
                            usedAnalog,
                            analogFramePerFrame,
                            analogFormat,
                            processor,
                            dataType
                            );

                        // POINT
                        if(usedTrajectory > 0)
                        {
                            for (int idTraj = 0; idTraj < usedTrajectory; idTraj++)
                            {
                                points[idTraj].Add(frame.PointFrame[idTraj]);
                            }
                        }
                        
                        // ANALOG
                        if(usedAnalog > 0)
                        {
                            for (int idAnalog = 0; idAnalog < usedAnalog; idAnalog++)
                            {
                                for (int idAnalogFrame = 0; idAnalogFrame < frame.AnalogFrame.Count; idAnalogFrame++)
                                {
                                    analogs[idAnalog].Add(frame.AnalogFrame[idAnalogFrame]);
                                }
                            }
                        }
                    }
                    catch (EndOfStreamException e)
                    {
                        // Support file that are missing data compared to the advertised number of frame and parameter values.
                        // There is just too many of those files in the examples to just discard them.
                        Console.Error.WriteLine($"WARNING: the file does not contains enough data for the expected frame number. It is missing {framesNumber - i} frames.");
                        break;
                    }
                }
            }
            else
            {
                throw new NotSupportedException("The C3D file data is neither stored in a supported format: INT16 or FLOAT32.");
            }
            return (points, analogs);
        }

        private static (List<C3dFilePoint>, List<long[]>) ReadDataFrame(
            FileStream c3dStream,
            int usedTrajectory,
            float pointScale,
            int usedAnalog,
            int analogFramePerFrame,
            AnalogFormatFlag analogFormat,
            ProcessorType processor,
            C3dParameterDataType dataTypeFile
            )
        {
            List<C3dFilePoint> points = new List<C3dFilePoint>();
            List<long[]> analogs = new List<long[]>();

            // Get POINTS
            for (int i = 0; i < usedTrajectory; i++)
            {
                List<float> pointValues = new List<float>();
                for (int j = 0; j < 3; j++)
                {
                    byte[] buffer = new byte[(int)dataTypeFile];
                    c3dStream.ReadExactly(buffer);
                    // INT FORMAT
                    if (dataTypeFile == C3dParameterDataType.INT16)
                    {
                        pointValues.Add(C3dBytesConvertor.ToInt(buffer, processor) * pointScale);
                    }
                    // FLOAT FORMAT
                    else
                    {
                        pointValues.Add(C3dBytesConvertor.ToFloat(buffer, processor));
                    }
                    
                }

                byte[] camSignResBytesArray;
                // INT FORMAT
                if (dataTypeFile == C3dParameterDataType.INT16)
                {
                    byte[] bufferCamSignRes = new byte[(int)dataTypeFile];
                    c3dStream.ReadExactly(bufferCamSignRes);

                    short valueCamSignRes = (short)C3dBytesConvertor.ToInt(bufferCamSignRes, processor);
                    camSignResBytesArray = BitConverter.GetBytes(valueCamSignRes);
                }
                // FLOAT FORMAT
                else
                {
                    byte[] floatCamSignResidualBuffer = new byte[4];
                    c3dStream.ReadExactly(floatCamSignResidualBuffer);
                    // TODO: Handle out of range value but that shouldn't happen
                    // According to page 51 of the C3D User Guide, you have to convert the float32 to a signed int16. 
                    // We therefore don't expect any value out of bond, but just in case we will put a warning
                    float floatCamSignResidual = C3dBytesConvertor.ToFloat(floatCamSignResidualBuffer, processor);

                    // TODO: Reactivate for publication. Too many files badly done which create way too much warnings.
                    // It seems that it is done on purpose though.
                    if (floatCamSignResidual > 32768)
                    {
                        if (floatCamSignResidual > 65536)
                        {
                            //Console.WriteLine($"WARNING: Camera mask and Residual Float32 value overflowed the Int16 format. Value: {floatCamSignResidual}");
                        }
                        else
                        {
                            //Console.WriteLine($"WARNING: Camera mask and Residual Float32 value was above the signed limit of Int16 format. Value: {floatCamSignResidual}");
                        }
                    }
                    camSignResBytesArray = BitConverter.GetBytes((short)(int)floatCamSignResidual);
                }

                byte camAndSign;
                int residualInt;
                if (BitConverter.IsLittleEndian)
                {
                    camAndSign = camSignResBytesArray[1];
                    residualInt = camSignResBytesArray[0];
                }
                else
                {
                    camAndSign = camSignResBytesArray[0];
                    residualInt = camSignResBytesArray[1];
                }
                CameraMaskVector cameraMask = GetCameraMask(camAndSign);

                // Cf C3d.Save()
                // That way we only provide what is actually viable precision of the residual
                // and don't induce any false sense of increased precision with the many decimal due to the multiplication by ScaleFactor.
                // It also help "not corrupting" the residual data. As it still corrupt it on the first read, due to the limitation of precision imposed by SHARP3D 
                int decimalPlaces = Math.Max(0, -(int)Math.Ceiling(Math.Log10(pointScale)));
                //double result = Math.Round((double)trajectory.Residual[idFrame], decimalPlaces);
                float averageResidual = (float)Math.Round(residualInt * pointScale, decimalPlaces);

                points.Add(new C3dFilePoint
                {
                    Coordinate = new Vector3
                    {
                        X = pointValues[0],
                        Y = pointValues[1],
                        Z = pointValues[2],
                    },
                    AverageResidual = averageResidual,
                    CameraMask = cameraMask,
                    Raw = IsRaw(camAndSign, residualInt),
                    Valid = IsValid(camAndSign)
                });
            }

            // Get Analogs
            for (int i = 0; i < analogFramePerFrame; i++)
            {
                long[] oneFullAnalogsSample = new long[usedAnalog];
                for (int j = 0; j < usedAnalog; j++)
                {
                    byte[] buffer = new byte[(int)dataTypeFile];
                    c3dStream.ReadExactly(buffer);
                    if (dataTypeFile == C3dParameterDataType.INT16)
                    {
                        // As per page 58 of the C3D User Guide
                        switch (analogFormat)
                        {
                            case AnalogFormatFlag.UNSIGNED:
                                oneFullAnalogsSample[j] = C3dBytesConvertor.ToUInt(buffer, processor);
                                break;
                            default:
                                oneFullAnalogsSample[j] = C3dBytesConvertor.ToInt(buffer, processor);
                                break;
                        }
                    }
                    else
                    {
                        // I can't remember why I am doing this line below. Test without
                        //rawAnalogSampleInt = (int)(rawAnalogSampleFloat > 0 ? Math.Ceiling(rawAnalogSampleFloat) : Math.Floor(rawAnalogSampleFloat));
                        oneFullAnalogsSample[j] = (long)C3dBytesConvertor.ToFloat(buffer, processor);
                    }
                }
                analogs.Add(oneFullAnalogsSample);
            }
            return (points, analogs);
        }

        /// <summary>
        /// Determines if a point is raw or interpolated based on camera/sign byte and residual.
        /// </summary>
        /// <param name="camAndSign">The camera and sign byte.</param>
        /// <param name="residual">The residual value.</param>
        /// <returns>True if the point is raw; otherwise, false.</returns>
        private static bool IsRaw(byte camAndSign, int residual)
        {
            if (camAndSign == 0b00000001 || residual == 0)
            {
                return false;
            }
            else
            {
                return true;
            }
        }

        private static bool IsValid(byte camSign)
        {
            sbyte signedCamSign = (sbyte)camSign;
            return signedCamSign < 0 ? false : true;
        }

        private static CameraMaskVector GetCameraMask(byte camAndSign) 
        {
            CameraMaskVector cameraMask = new CameraMaskVector();
            for (int i = 0; i < 7; i++) // Loop through all 8 bits
            {
                int mask = 1 << i; // Create a mask for the i-th bit
                cameraMask[i] = (camAndSign & mask) != 0; // Check if the bit is set
            }
            return cameraMask;
        }
    }
}
