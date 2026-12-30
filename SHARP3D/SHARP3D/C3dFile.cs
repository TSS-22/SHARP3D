using SHARP3D.Decoder;
using SHARP3D.Exceptions;
using SHARP3D.IO;
using SHARP3D.IO.Header;
using SHARP3D.IO.Parameter;
using SHARP3D.Utils.Enum;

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

        public List<List<long[]>> Analogs = new List<List<long[]>>();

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

                // Setup to bring the values needed to get the data
                // Carefull sometimes there are no analogs.
                int analogChannelNumber = Parameters.TryGetParameter("analog", "used")?.Data?.GetValue(0) as int? ?? 0;
                float frameNumber = GetNumberOfFrame();
                int analogFramePerFrame = ComputeAnalogFramesPerFrame(
                    Parameters.TryGetParameter("point", "rate")?.Data?.GetValue(0) as float? ?? 1.0f,
                    Parameters.TryGetParameter("analog", "rate")?.Data?.GetValue(0) as float? ?? 0.0f
                    );
                Info.AnalogFormat = AnalogFormatFlag.SIGNED;
                Array? analogFormat = Parameters.TryGetParameter("analog", "format")?.Data;
                if(
                    analogFormat == null ||
                    analogFormat.Length == 0 ||
                   ( analogFormat.GetValue(0) as char? ?? (char)'U') == 'U')
                {
                    Info.AnalogFormat = AnalogFormatFlag.UNSIGNED;
                }
                else if ((analogFormat.GetValue(0) as char?) == 'S')
                {
                    Info.AnalogFormat = AnalogFormatFlag.SIGNED;
                }
                else
                {
                    Info.AnalogFormat = AnalogFormatFlag.UNKNOWN;
                }

                (Points, Analogs) = DataDecoder.FromFileStream(
                        fileStream,
                        Info.ProcessorFile,
                        Info.DataTypeFile,
                        Header.PointerToDataSection,
                        frameNumber,
                        GetNumberMarkerPerFrame(
                            frameNumber,
                            analogChannelNumber,
                            analogFramePerFrame,
                            Header.MarkersPerFrame,
                            Parameters.TryGetParameter("point", "used")?.Data?.GetValue(0) as int? ?? 0,
                            Header.PointerToDataSection,
                            fileStream.Length,
                            Info.DataTypeFile
                            ),
                        analogChannelNumber,
                        Header.ScaleFactor,
                        analogFramePerFrame,
                        Info.AnalogFormat
                    );
            }
            finally
            {
                fileStream.Dispose();
            }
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
        internal int ComputeAnalogFramesPerFrame(float pointRate, float analogRate)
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

        // As per https://tss-22.github.io/SHARP3D/c3d_docs/appendix/3d-frame-count/reading.html#sharp3d-heuristic
        internal float GetNumberOfFrame() {
            // As per page 93 and 94 of the C3D User Guide
            // LONG_FRAMES
            //float longFrameNumber = GetObjectToNumericValue(Parameters.TryGetParameter("point", "long_frames")?.Data?.GetValue(0) ?? 0);
            float longFrameNumber = Parameters.TryGetParameter("point", "long_frames")?.Data?.GetValue(0) as float? ?? 0.0f;
            if (longFrameNumber > 0)
            {
                return longFrameNumber;
            }

            // TRIAL
            // As per page 99,100 and 101 of the C3D User Guide.
            C3dFileParameter? trialActualStartField = Parameters.TryGetParameter("trial", "actual_start_field");
            C3dFileParameter? trialActualEndField = Parameters.TryGetParameter("trial", "actual_end_field");

            if (
                (trialActualEndField != null) &&
                (trialActualStartField != null) &&
                (trialActualEndField.Data != null) &&
                (trialActualStartField.Data != null)
                )
            {
                // For the mighty sample 34 from Xsens motion capture system
                object? start0 = null;
                object? start1 = null;
                if (trialActualStartField.Data.Rank == 1)
                {
                    start0 = trialActualStartField.Data.GetValue(0);
                    start1 = trialActualStartField.Data.GetValue(1);
                }
                else
                {
                    start0 = trialActualStartField.Data.GetValue(0,0);
                    start1 = trialActualStartField.Data.GetValue(0,1);
                }
                object? end0 = null;
                object? end1 = null;
                if (trialActualEndField.Data.Rank == 1)
                {
                    end0 = trialActualEndField.Data.GetValue(0);
                    end1 = trialActualEndField.Data.GetValue(1);
                }
                else 
                {
                    end0 = trialActualEndField.Data.GetValue(0,0);
                    end1 = trialActualEndField.Data.GetValue(0,1);
                }
                    
                if (end0 is not null && end1 is not null && start0 is not null && start1 is not null)
                {
                    (int, int) trialEndValue = (Convert.ToInt32(end0), Convert.ToInt32(end1));
                    (int, int) trialStartValue = (Convert.ToInt32(start0), Convert.ToInt32(start1));
                    
                    int firstFrame = -1;
                    int lastFrame = -1;

                    firstFrame = trialStartValue.Item1 + trialStartValue.Item2 * 65535;
                    lastFrame = trialEndValue.Item1 + trialEndValue.Item2 * 65535;

                    if ((firstFrame < 0) || (lastFrame < 0))
                    {
                        throw new C3dBadFrameNumberFormatingException("TRIAL group badly formatted");
                    }
                    // Some files have some values in BADC. Oh my fucking god.
                    if (lastFrame - firstFrame + 1 > 0)
                    {
                        return lastFrame - firstFrame + 1;
                    }
                }
            }

            // FRAMES
            // As per page 66 of the C3D User Guide
            float frameNumber = 0.0f;
            C3dFileParameter? frameParameter = Parameters.TryGetParameter("point", "frames");
            if (frameParameter == null ||
                frameParameter.Data == null ||
                frameParameter.Data.Length == 0 ||
                frameParameter!.Data!.GetValue(0) == null
                )
            {
                throw new C3dBadFormatingException("Impossible to find valid frame number. See https://tss-22.github.io/SHARP3D/c3d_docs/appendix/3d-frame-count/reading.html#sharp3d-heuristic for more details on our detection algorithm.");
            }
            else if (frameParameter!.Data!.GetValue(0)!.GetType() == typeof(int))
            {
                frameNumber = (float)Convert.ToInt32(frameParameter!.Data!.GetValue(0)!);
            }
            else if (frameParameter!.Data!.GetValue(0)!.GetType() == typeof(float))
            {
                frameNumber = Convert.ToSingle(frameParameter!.Data!.GetValue(0)!);
            }

            return frameNumber;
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
        /// <param name="dataTypeFile">The <see cref="C3dParameterDataType"/> of the C3D file.</param>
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
        internal int GetNumberMarkerPerFrame(
            float frameNumber,
            int analogChannels,
            int analogSamplePerFrame,
            int headerPointUsed,
            int parameterPointUsed,
            int pointerDataSection,
            long c3dStreamLength,
            C3dParameterDataType dataTypeFile) 
        {
            float lengthFromHeader = frameNumber * (headerPointUsed * 4 + analogSamplePerFrame * analogChannels) * (int)dataTypeFile + pointerDataSection;
            float lengthFromParameter = frameNumber * (parameterPointUsed * 4 + analogSamplePerFrame * analogChannels) * (int)dataTypeFile + pointerDataSection;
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
            foreach (List<C3dFilePoint> points in Points)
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

        /// <summary>
        /// Extracts an integer value from a given object, handling multiple numeric types.
        /// </summary>
        /// <param name="value">The object to extract the integer value from. Can be an int, float, double, or null.</param>
        /// <returns>
        /// The integer value of the object if it is an int, float, or double.
        /// If the object is null or of an unsupported type, returns 0.
        /// </returns>
        private int GetObjectToNumericValue(object? value)
        {
            return value switch
            {
                int i => i,
                float f => (int)f,
                double d => (int)d,
                _ => 0 // Default value if none of the above
            };
        }
    }
}
