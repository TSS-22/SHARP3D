using SHARP3D.Decoder;
using SHARP3D.Exceptions;
using SHARP3D.IO.Data;
using SHARP3D.IO.Header;
using SHARP3D.IO.Parameter.General;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using SHARP3D.Utils.Structure;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

[assembly: InternalsVisibleTo("SHARP3D.Test")]
[assembly: InternalsVisibleTo("SHARP3D.Explorer")] // To remove for production
// TODO : attention I made poor choice in the visibility of function. Will need to sort that out for the first release
namespace SHARP3D
{
    /// <summary>
    /// Represents a C3D file, providing methods for processing headers, parameters, loading, saving, and binary conversion.
    /// </summary>
    /// <remarks>
    /// This class encapsulates all the functionality needed to read, parse, and manipulate C3D files,
    /// including header information, parameters, and data frames.
    /// </remarks>
    public class C3dFile
    {
        public C3dFileInfo Info { get; set; } = new C3dFileInfo();
        /// <summary>
        /// Gets or sets the header information of the C3D file.
        /// </summary>
        public C3dFileHeader Header { get; set; } = new C3dFileHeader();

        /// <summary>
        /// Gets or sets the collection of parameters in the C3D file.
        /// </summary>
        public C3dFileParameterSection Parameters { get; set; } = new C3dFileParameterSection();

        public List<List<C3dFilePoint>> Points = new List<List<C3dFilePoint>>();

        public List<List<float[]>> Analogs = new List<List<float[]>>();

        /// <summary>
        /// Initializes a new instance of the <see cref="C3dFile"/> class.
        /// </summary>
        internal C3dFile() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="C3dFile"/> class with the specified file stream.
        /// </summary>
        /// <param name="fileStream">The file stream to read the C3D file from.</param>
        public C3dFile(string filePath)
        {
            FileStream fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            try
            {
                Info.FilePath = filePath;
                Info.FileLength = fileStream.Length;
                Info.ProcessorFile = HeaderDecoder.GetProcessorType(fileStream);
                Info.DataTypeFile = HeaderDecoder.GetDataType(fileStream);
                
                Header = HeaderDecoder.FromFileStream(fileStream);

                Parameters = ParameterDecoder.FromFileStream(fileStream, Info.ProcessorFile, Header.PointerToParameterSection, Header.PointerToDataSection);

                uint recomputedBit = 0;
                // Carefull sometimes there are no analogs.
                (Points, Analogs, recomputedBit) = DataDecoder.FromFileStream(
                        fileStream,
                        Info.ProcessorFile,
                        Info.DataTypeFile,
                        Header.PointerToDataSection,
                        framesNumber: ,
                        markersPerFrame: ,
                        analogChannels: ,
                        pointScale: ,
                        ComputeAnalogframesPerFrame(),
                        GetAnalogFormat()
                    );
                // TODO: deal with recomputed bit
            }
            finally
            {
                fileStream.Dispose();
            }
        }

        internal int[] GetAnalogOffset(int analogUsed, AnalogFormatFlag analogFormat)
        {
            // Some software have the analogoff set as a float.
            //int analogOffset = 0;
            int[] analogOffset = new int[analogUsed];
            try
            {
                analogOffset = GetParameter("analog", "offset").Data?
                    .OfType<object>()
                    .Select(obj => Convert.ToInt32(obj))
                    .ToArray() ?? Array.Empty<int>();

            }
            catch (IndexOutOfRangeException) { }
            catch (ParameterNotFoundException ex) { }
            return analogOffset;
        }

        internal string[] GetXParameters(int used, string group, string parameter)
        {
            // For POINT: and ANALOG:
            // LABELS, DESCRIPTIONS and UNITS
            // Check the length of group used.
            // Go by chunk of 255 used values and look for the adequate GROUP:PARAMETERX.
            int numberOfParameters = (int)Math.Ceiling((double)used / 255);
            // Create place holder and associated global index for ease of use.
            string[] parameterValue = new string[used];
            int paramIndex = 0;
            int paramLeft = used;
            bool isLastParam = false;

            for (int i = 0; i < numberOfParameters; i++)
            {
                // Check if this is the last parameter number to check
                if (paramLeft <= 255)
                {
                    isLastParam = true;
                }
                // Get the number of parameter to extract
                int paramInBatchToDo = isLastParam ? paramLeft : 255;

                // Get the right parameter name
                // Because LABELS == LABELS1.
                // In parameterX, the first one is implicit X == 1
                // Therefore X "start" at 2
                string parameterName = $"{parameter}{i + 1}";
                if (i == 0)
                {
                    parameterName = parameter;
                }

                // Process Parameters
                try
                {
                    char[,]? param = GetParameter(group, parameterName).Data as char[,];
                    if (param != null)
                    {
                        // Check if I have the right number of parameters instance (second dimension of the char array).
                        // Some files have too much analog channels vs what is actually used. 
                        int paramInBatch = param.GetLength(1) >= paramInBatchToDo? paramInBatchToDo : param.GetLength(1);

                        for (int j = 0; j < paramInBatch; j++)
                        {
                            List<char> tempCharParam = new List<char> { };
                            for (int k = 0; k < param.GetLength(0); k++)
                            {
                                tempCharParam.Add(param[k, j]);
                            }

                            byte[] utf8Bytes = tempCharParam.Select(c => (byte)c).ToArray();
                            parameterValue[paramIndex] = Encoding.UTF8.GetString(utf8Bytes).Trim().TrimEnd('\0');

                            paramInBatchToDo--;
                            paramLeft--;
                            paramIndex++;
                        }

                        // If there is some left over
                        for (int j = 0; j < paramInBatchToDo; j++)
                        {
                            parameterValue[paramIndex] = $"Index {paramIndex + 1}. No {parameterName[..^1].ToLower()} provided.";
                            paramLeft--;
                            paramIndex++;
                        }
                    }
                    else
                    {
                        // We throw an exception because the GROUP:PARAMETERX was not populated at all. 
                        // It should not happen though, as it is either gonna be filled, not enough filled, or absent
                        throw new NullReferenceException($"{group.ToUpper()}:{parameterName.ToUpper()} is not populated.");
                    }
                    
                }
                catch (Exception ex) when (ex is ParameterNotFoundException || ex is NullReferenceException)
                {
                    Console.Error.WriteLine($"WARNING: Error with {group.ToUpper()}:{parameterName.ToUpper()}: {ex.Message}. Defaulting to default values for {group.ToUpper()}:{parameterName.ToUpper()} .");
                    for (int j = 0; j < paramInBatchToDo; j++)
                    {
                        parameterValue[paramIndex] = $"Index {paramIndex + 1}. No {parameterName[..^1].ToLower()} provided.";
                        paramLeft--;
                        paramIndex++;
                    }
                }
                //if (isLastParam == true)
                //{
                //    break;
                //}
            }

            return parameterValue;
        }


        /// <summary>
        /// Calculates the number of analog samples per 3D frame.
        /// </summary>
        /// <param name="pointRate">
        /// The acquisition rate of the 3D point data, in Hz.
        /// </param>
        /// <param name="analogRate">
        /// The acquisition rate of the analog data, in Hz.
        /// </param>
        /// <returns>
        /// The number of analog samples per 3D frame, as an integer.
        /// </returns>
        /// <remarks>
        /// The result is calculated as the ratio of <paramref name="analogRate"/> to <paramref name="pointRate"/>.
        /// If this ratio is not an integer, the function will try to recover this value from the word 10 of the header, according to the page 27 of the <see href="https://www.c3d.org/docs/C3D_User_Guide.pdf">C3D User guide</see>, as the C3D file format requires this ratio to be an integer.
        /// We started using the division of the analog rate and the point rate due to the descriptions in the Data section of the guide and because some files don't have an actual valid value in WORD 10 of the C3D headers, but some badly formatted files require the use of WORD 10 of the C3D headers.
        /// </remarks>
        public int ComputeAnalogframesPerFrame(float pointRate, float analogRate)
        {
            float analogSamplePerFrame;
            if (analogRate > pointRate) 
            {
                analogSamplePerFrame = analogRate / pointRate;
            }
            else
            {
                analogSamplePerFrame = pointRate / analogRate;
            }
            if (Math.Abs(analogSamplePerFrame - (int)analogSamplePerFrame) > 0)
            {
                return Header.AnalogFramePerDataFrame;
            }
            else
            {
                return (int)analogSamplePerFrame;
            }
        }

        // TODO: Clean that shit using the TryGetParameter and such from the new ParameterSection
        internal int GetFrame() {
            // As per page 93 and 94 of the C3D User Guide
            try
            {
                int frameNumber = GetObjectToNumericValue(GetParameter("point", "long_frames").Data?.GetValue(0));
                if (frameNumber > 0)
                {
                    return frameNumber;
                }
                else
                {
                    throw new C3dBadFrameNumberFormatingException("");
                }
            }
            catch (ParameterNotFoundException e)
            {
                // Do nothing and try the other parameters
            }
            catch (KeyNotFoundException e)
            {
                // Do nothing and try the other parameters
            }
            catch (C3dBadFrameNumberFormatingException e) 
            { 
            
            }

            // As per page 99,100 and 101 of the C3D User Guide.
            try
            {
                C3dFileParameter trialActualStartField = GetParameter("trial", "actual_start_field");
                C3dFileParameter trialActualEndField = GetParameter("trial", "actual_end_field");
                int firstFrame = -1;
                int lastFrame = -1;

                int frameCount;
                try
                {
                    firstFrame = GetObjectToNumericValue(trialActualStartField.Data.GetValue(0)) + GetObjectToNumericValue(trialActualStartField.Data.GetValue(1)) * 65535;
                }
                catch(ArgumentException ex)
                {
                    // To make Sample34 work
                    firstFrame = GetObjectToNumericValue(trialActualStartField.Data.GetValue(0,0)) + GetObjectToNumericValue(trialActualStartField.Data.GetValue(0,1)) * 65535;
                }

                try
                {
                    lastFrame = GetObjectToNumericValue(trialActualEndField.Data.GetValue(0)) + GetObjectToNumericValue(trialActualEndField.Data.GetValue(1)) * 65535;
                }
                catch(ArgumentException ex)
                {
                    // To make Sample34 work
                    lastFrame = GetObjectToNumericValue(trialActualEndField.Data.GetValue(0,0)) + GetObjectToNumericValue(trialActualEndField.Data.GetValue(0,1)) * 65535;
                }

                if ((firstFrame <0) || (lastFrame < 0))
                {
                    throw new C3dBadFrameNumberFormatingException("TRIAL group badly formatted");
                }
                // Some files have some values in BADC. Oh my fucking god.
                if (lastFrame - firstFrame + 1 > 0)
                {
                    return lastFrame - firstFrame + 1;
                }
                else
                {
                    throw new C3dBadFrameNumberFormatingException("");
                }
                    
            }
            catch (ParameterNotFoundException e)
            {
                // Do nothing and try the other parameters
            }
            catch (KeyNotFoundException e)
            { 
                // Do nothing and try the other parameters
            }
            catch (C3dBadFrameNumberFormatingException) { }

            // As per page 66 of the C3D User Guide
            return GetObjectToNumericValue(GetParameter("point", "frames").Data?.GetValue(0));
        }

        /// <summary>
        /// Extracts an integer value from a given object, handling multiple numeric types.
        /// </summary>
        /// <param name="value">The object to extract the integer value from. Can be an int, float, double, or null.</param>
        /// <returns>
        /// The integer value of the object if it is an int, float, or double.
        /// If the object is null or of an unsupported type, returns 0.
        /// </returns>
        internal int GetObjectToNumericValue(object? value)
        {
            return value switch
            {
                int i => i,
                float f => (int)f,
                double d => (int)d,
                _ => 0 // Default value if none of the above
            };
        }


        /// <summary>
        /// Return the right amount of marker per frame.
        /// </summary>
        /// <param name="frameNumber">The number of frame in the C3D file.</param>
        /// <param name="analogChannels">The number of analog channels.</param>
        /// <param name="analogSamplePerFrame">The number of analog sample per Data Frame.</param>
        /// <param name="headerPointUsed">The value of POINT:USED present from the Header section.</param>
        /// <param name="parameterPointUsed">The value of POINT:USED present from the Parameter section.</param>
        /// <param name="pointerDataSection">The value the pointer to the Data section.</param>
        /// <param name="c3dStreamLength">The length in bytes of the C3D file.</param>
        /// <param name="dataTypeFile">The <see cref="DataType"/> of the C3D file.</param>
        /// <returns>The actual amount of marker per frame.</returns>
        /// <remarks>
        /// Some file have bad construction and features wrong value in either HEADER:POINT:USED or PARAMETER:POINT:USED. Reading them then comes down to luck.
        /// Despite the fact that the creator of those file messed up, they might still be usable.
        /// We assume the following values to be always truthful:
        /// <list type="bullet">
        ///     <item>PARAMETER:POINT:FRAME</item>
        ///     <item>PARAMETER:POINT:RATE</item>
        ///     <item>PARAMETER:ANALOG:RATE</item>
        /// </list>
        /// And that at least either the HEADER or PARAMETER value of POINT:USED is truthful.
        /// </remarks>
        /// <exception cref="C3dBadFormatingException">
        /// Thrown if no value of POINT:USED is valid for the amount of frame in the file.
        /// </exception>
        internal int GetRightAmountMarkerPerFrame(
            int frameNumber,
            int analogChannels,
            int analogSamplePerFrame,
            int headerPointUsed,
            int parameterPointUsed,
            int pointerDataSection,
            long c3dStreamLength,
            DataType dataTypeFile) 
        {
            long lengthFromHeader = frameNumber * (headerPointUsed * 4 + analogSamplePerFrame * analogChannels) * (int)dataTypeFile + pointerDataSection;
            long lengthFromParameter = frameNumber * (parameterPointUsed * 4 + analogSamplePerFrame * analogChannels) * (int)dataTypeFile + pointerDataSection;
            if (lengthFromHeader == lengthFromParameter || lengthFromHeader <= c3dStreamLength && lengthFromParameter > c3dStreamLength)
            {
                return headerPointUsed;
            }
            else if (lengthFromParameter <= c3dStreamLength && lengthFromHeader > c3dStreamLength)
            {
                return parameterPointUsed;
            }
            else
            {
                throw new C3dIncompatiblePointUsedValuesException("Incompatible values of HEADER:POINT:USED and PARAMETER:POINT:USED in regard to file length.");
            }
        }

        // If I Get it by computation, then I should only get it this way and not store it ?
        // C3D fucking sucks ass
        public float ComputeScaleFactor()
        {
            float maxValue = 0f;
            foreach (List<C3dFilePoint> points in Data.Points)
            {
                foreach (C3dFilePoint point in points)
                {
                    for(int i = 0; i < point.Coordinate.Length(); i++)
                    {
                        if (point.Coordinate[i] > maxValue)
                        {
                            maxValue = point.Coordinate[i];
                        }
                    }
                }
            }
            return maxValue / 32000;
        }


    }
}
