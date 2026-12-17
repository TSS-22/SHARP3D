using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using SHARP3D.Utils.Structure;
using System.Numerics;

namespace SHARP3D.Decoder
{
    /// <summary>
    /// Provides helper methods for reading, parsing, and processing C3D file data.
    /// </summary>
    /// <remarks>
    /// This class contains utility methods to simplify common operations on C3D files,
    /// such as reading data frames, processing points and analogs, and validating data integrity.
    /// </remarks>
    internal static class DataDecoder
    {
        /// <summary>
        /// Reads and parses C3D data from a file stream using the provided context.
        /// </summary>
        /// <param name="context">The <see cref="C3dFileDataContext"/> containing file stream and metadata.</param>
        /// <returns>A <see cref="C3dFileData"/> object containing parsed points and analogs. And an int containing the ANALOG:BITS guesstimate.</returns>
        /// <exception cref="EndOfStreamException">
        /// Many of the file given by the C3D organization as example to test any C3D app present too little data for the amount of frame advertised in regards to their parameters value. 
        /// Due to the fact that they still showcase valid data till the cutoff, we decided to provide our library with a non punitive approach: this function will read frames from a C3D file till it either reach the number of frame advertised (best case, and what should be the norm) or reach the end of the stream (worst case).
        /// That said we do not approve of the practice of cutting off mid-frames.
        /// </exception>
        /// <exception cref="NotSupportedException">
        /// Thrown if the data type is not supported (neither INT16 nor FLOAT32).
        /// </exception>
        internal static (List<List<C3dFilePoint>>, List<List<long[]>>) FromFileStream(
            FileStream c3dStream,
            ProcessorType processor,
            C3dParameterDataType dataType,
            int pointerToDataSection,
            int framesNumber,
            int usedTrajectory,
            int usedAnalog,
            float pointScale,
            int analogFramePerFrame,
            AnalogFormatFlag analogFormat
            ) 
        {
            // TODO: Add the check for AnalogSamplePerFrame, total number of analog sample must be a mutliple of this. In the way the c3d file is done there is a better way to check for that I think
            c3dStream.Seek(pointerToDataSection, SeekOrigin.Begin);

            List<List<C3dFilePoint>> points = new List<List<C3dFilePoint>>();
            List<List<long[]>> analogs = new List<List<long[]>>();
            int maxAnalogSample = 0;

            for (int i = 0; i < framesNumber; i++)
            {
                try
                {
                    (List<C3dFilePoint> PointFrame, List<long[]> AnalogFrame) frame;
                    switch (dataType)
                    {
                        case C3dParameterDataType.INT16:
                            frame = ReadDataFrameInt16(
                                c3dStream,
                                usedTrajectory,
                                pointScale,
                                usedAnalog,
                                analogFramePerFrame,
                                analogFormat,
                                processor
                                );
                            break;
                        case C3dParameterDataType.FLOAT32:
                            frame = ReadDataFrameFloat32(
                                c3dStream,
                                usedTrajectory,
                                pointScale,
                                usedAnalog,
                                analogFramePerFrame,
                                analogFormat,
                                processor
                                );
                            break;
                        default:
                            throw new NotSupportedException("The C3D file data is neither stored in a supported format: INT16 or FLOAT32.");
                    }
                    // This is not good because we get [idChannel/Traj][value]
                    // And we store it as [idFrame][idChannel/Traj][value]
                    points.Add(frame.Item1);
                    analogs.Add(frame.Item2);
                }
                catch (EndOfStreamException e)
                {
                    // Support file that are missing data compared to the advertised number of frame and parameter values.
                    // There is just too many of those files in the examples to just discard them.
                    Console.Error.WriteLine($"WARNING: the file does not contains enough data for the expected frame number. It is missing {framesNumber - i} frames.");
                    break;
                }
            }
            return (points, analogs);
        }

        
        /// <summary>
        /// Reads a data frame with INT16 data type.
        /// </summary>
        /// <param name="context">The <see cref="C3dFileDataContext"/> containing file stream and metadata.</param>
        /// <returns>A tuple containing arrays of points and analogs for the frame and maximum value of the raw sample.</returns>
        private static (List<C3dFilePoint>, List<long[]>) ReadDataFrameInt16(
            FileStream c3dStream,
            int usedTrajectory,
            float pointScale,
            int usedAnalog,
            int analogFramePerFrame,
            AnalogFormatFlag analogFormat,
            ProcessorType processor
            ) 
        {
            List<C3dFilePoint> points = new List<C3dFilePoint>();
            List<long[]> analogs = new List<long[]>();

            // Get POINTS
            for (int i = 0; i < usedTrajectory; i++)
            {
                List<float> pointValues = new List<float>();
                for (int j=0; j < 3; j++)
                { 
                    byte[] buffer = new byte[2];
                    c3dStream.ReadExactly(buffer);
                    pointValues.Add(C3dBytesConvertor.ToInt(buffer, processor) * pointScale);
                }
                byte[] bufferCamSignRes = new byte[2];
                c3dStream.ReadExactly(bufferCamSignRes);

                short valueCamSignRes = (short) C3dBytesConvertor.ToInt(bufferCamSignRes, processor);
                byte[] CamSignResBytesArray = BitConverter.GetBytes(valueCamSignRes);
                
                byte camAndSign;
                int residualInt;
                if (BitConverter.IsLittleEndian) 
                {
                    camAndSign = CamSignResBytesArray[1];
                    residualInt = CamSignResBytesArray[0];
                }
                else
                {
                    camAndSign = CamSignResBytesArray[0];
                    residualInt = CamSignResBytesArray[1];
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
                    byte[] buffer = new byte[2];
                    c3dStream.ReadExactly(buffer);
                    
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
                analogs.Add(oneFullAnalogsSample);
            }
            return (points, analogs);
        }

        /// <summary>
        /// Reads a data frame with FLOAT32 data type.
        /// </summary>
        /// <param name="context">The <see cref="C3dFileDataContext"/> containing file stream and metadata.</param>
        /// <returns>A tuple containing arrays of points and analogs for the frame.</returns>
        private static (List<C3dFilePoint>, List<long[]>) ReadDataFrameFloat32(
            FileStream c3dStream,
            int usedTrajectory,
            float pointScale,
            int usedAnalog,
            int analogFramePerFrame,
            AnalogFormatFlag analogFormat,
            ProcessorType processor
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
                    byte[] buffer = new byte[4];
                    c3dStream.ReadExactly(buffer);
                    pointValues.Add(C3dBytesConvertor.ToFloat(buffer, processor));
                }
                byte[] floatCamSignResidualBuffer = new byte[4];
                c3dStream.ReadExactly(floatCamSignResidualBuffer);
                // TODO: Handle out of range value but that shouldn't happen
                // According to page 51 of th C3D User Guide, you have to convert the float32 to a signed int16. 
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
                byte[] intCamSignResidual = BitConverter.GetBytes((short)(int)floatCamSignResidual);

                byte camAndSign;
                int residualInt;
                if (BitConverter.IsLittleEndian)
                {
                    camAndSign = intCamSignResidual[1];
                    residualInt = intCamSignResidual[0];
                }
                else
                {
                    camAndSign = intCamSignResidual[0];
                    residualInt = intCamSignResidual[1];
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
            float rawAnalogSampleFloat;
            int rawAnalogSampleInt;
            for (int i = 0; i < analogFramePerFrame; i++)
            {
                float[] oneFullAnalogsSample = new float[usedAnalog];
                for (int j = 0; j < usedAnalog; j++)
                {
                    byte[] buffer = new byte[4];
                    c3dStream.ReadExactly(buffer);
                    rawAnalogSampleFloat = C3dBytesConvertor.ToFloat(buffer, processor);
                    // I can't remember why I am doing this line below
                    rawAnalogSampleInt = (int)(rawAnalogSampleFloat > 0 ? Math.Ceiling(rawAnalogSampleFloat) : Math.Floor(rawAnalogSampleFloat));
                    oneFullAnalogsSample[j] = (rawAnalogSampleFloat - context.AnalogOffset[j]) * usedAnalogcaleFactor[j] * context.AnalogGeneralScaleFactor;

                    // WARNING POSSIBLITY OF BUFFER OVERFLOW
                    try
                    {
                        if (!float.IsNaN(rawAnalogSampleFloat)
                            && maxRawAnalogSample < Math.Abs(rawAnalogSampleInt)
                            )
                        {
                            maxRawAnalogSample = Math.Abs(rawAnalogSampleInt);
                        }
                    }
                    catch(OverflowException ex)
                    {
                        // Buffer overflow
                        Console.WriteLine($"Buffer overflow while reading analog value from channel index {i}.");
                    }
                    
                    if (rawAnalogSampleFloat < 0)
                    {
                        isThereNegativeValues = true;
                    }
                }
                //analogValues.Add(oneFullAnalogsSample);
                analogs.Add(oneFullAnalogsSample);
            }
            // This is done so that we take into account if there are negatives value. If there are, that would impact the potential ADC range,
            // and therefore the ANALOG:BITS guesstimate.
            if (isThereNegativeValues)
            {
                maxRawAnalogSample = -maxRawAnalogSample;
            }
            // Then I think I can just return the list<float> as array for analog and the List<C3dDataPoint> and get going.
            return (points.ToArray(), analogs.ToArray(), maxRawAnalogSample);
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
