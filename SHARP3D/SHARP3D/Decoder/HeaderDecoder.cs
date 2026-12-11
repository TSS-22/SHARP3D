using SHARP3D.IO.Header;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using System.IO;


namespace SHARP3D.Decoder
{
    public static class HeaderDecoder
    {
        ///<summary>
        /// Parses a byte array into a <see cref="C3dFileHeader"/> struct.
        ///</summary>
        ///<param name="binaries">The byte array to parse.</param>
        ///<param name="processorFile">The <see cref="ProcessorType"/> used to interpret the byte order of the binary data.</param>
        ///<returns>A <see cref="C3dFileHeader"/> instance populated with the parsed data.</returns>
        // TODO: Try to "reverse compute" the scale factor. Indeed if it is just found by dividing the max absolute value by 32000, mathematically I can find it back with the max value read by the int16 value.
        // TODO: Implement method to parse binaries into C3dHeader struct.
        public static C3dFileHeader FromFileStream(FileStream c3dStream)
        {
            ProcessorType processorType = GetProcessorType(c3dStream);
            c3dStream.Seek(0, SeekOrigin.Begin);

            return new C3dFileHeader
            {
                PointerToParameterSection = (c3dStream.ReadByte() - 1) * 512,
                StorageFormat = Convert.ToChar(c3dStream.ReadByte()) == 'P' ? StorageFormat.ORIGINAL : StorageFormat.UNKOWN,
                MarkersPerFrame = C3dBytesConvertor.ToInt(binaries.Skip(2).Take(2).ToArray(), processorFile),
                AnalogSamplesPerFrame = C3dBytesConvertor.ToUInt(binaries.Skip(4).Take(2).ToArray(), processorFile),
                FirstFrameRawData = C3dBytesConvertor.ToInt(binaries.Skip(6).Take(2).ToArray(), processorFile),
                LastFrameRawData = C3dBytesConvertor.ToInt(binaries.Skip(8).Take(2).ToArray(), processorFile),
                MaxFrameIntepolationGap = C3dBytesConvertor.ToInt(binaries.Skip(10).Take(2).ToArray(), processorFile),
                ScaleFactor = Math.Abs(C3dBytesConvertor.ToFloat(binaries.Skip(12).Take(4).ToArray(), processorFile)),
                PointerToDataSection = (C3dBytesConvertor.ToInt(binaries.Skip(16).Take(2).ToArray(), processorFile) - 1) * 512, // I think the -1 comes from the fact that the guy that created the c3d don't like starting at index 0.
                AnalogFramePerDataFrame = C3dBytesConvertor.ToUInt(binaries.Skip(18).Take(2).ToArray(), processorFile),
                Rate3dFrame = C3dBytesConvertor.ToFloat(binaries.Skip(20).Take(4).ToArray(), processorFile),
                Support4charEventLabels = C3dBytesConvertor.ToInt(binaries.Skip(298).Take(2).ToArray(), processorFile) == 12345 ? true : false,
                EventsNb = C3dBytesConvertor.ToInt(binaries.Skip(300).Take(2).ToArray(), processorFile),
                Events = C3dFileHeaderEvent.EventsFromBinaries(
                    binaries.Skip(304).Take(208).ToArray(), // Event binaries
                    C3dBytesConvertor.ToInt(binaries.Skip(300).Take(2).ToArray(), processorFile), // Nb of events
                    C3dBytesConvertor.ToInt(binaries.Skip(298).Take(2).ToArray(), processorFile) == 12345 ? true : false, // Support 4 char event labels
                    processorFile
                    ), // Argument will need to be fixed
            };
        }

        /// <summary>
        /// Parses a byte array into a single <see cref="C3dFileHeaderEvent"/> instance.
        /// </summary>
        /// <param name="binEventTime">The byte array representing the event time.</param>
        /// <param name="binHeaderEventFlag">The byte array representing the event display flag.</param>
        /// <param name="binEventLabel">The byte array representing the event label.</param>
        /// <param name="supported4CharLabels">Indicates whether the C3D file supports 4-character event labels.</param>
        /// <param name="processorFile">The <see cref="ProcessorType"/> used to interpret the byte order of the binary data.</param>
        /// <returns>A <see cref="C3dFileHeaderEvent"/> instance populated with the parsed data.</returns>
        public static C3dFileHeaderEvent EventFromBinaries(
            byte[] binEventTime,
            byte[] binHeaderEventFlag,
            byte[] binEventLabel,
            bool supported4CharLabels,
            ProcessorType processorFile
            )
        {
            C3dFileHeaderEvent headerEvent = new C3dFileHeaderEvent();
            headerEvent.EventTime = C3dBytesConvertor.ToFloat(binEventTime, processorFile);
            headerEvent.DisplayFlag = HeaderEventFlagHelper.FromByte(binHeaderEventFlag[0]);
            // Assuming the label is a fixed length string of 16 bytes
            headerEvent.EventLabel = System.Text.Encoding.ASCII.GetString(binEventLabel, 0, supported4CharLabels ? 4 : 2).TrimEnd('\0');
            return headerEvent;
        }

        /// <summary>
        /// Gets the pointer to the parameter section in the C3D file.
        /// </summary>
        /// <param name="c3dStream">The file stream to read from.</param>
        /// <returns>The pointer to the parameter section.</returns>
        public static int GetPointerToParameterSection(FileStream c3dStream)
        {
            c3dStream.Seek(0, SeekOrigin.Begin);
            return (c3dStream.ReadByte() - 1) * 512;
        }

        /// <summary>
        /// Reads the processor type byte from the C3D file.
        /// </summary>
        /// <param name="c3dStream">The file stream to read from.</param>
        /// <returns>The processor type used to create the C3D file.</returns>
        public static ProcessorType GetProcessorType(FileStream c3dStream)
        {
            int parameterSectionPointer = GetPointerToParameterSection(c3dStream);
            c3dStream.Seek(parameterSectionPointer + 3, SeekOrigin.Begin);
            return (ProcessorType)c3dStream.ReadByte();
        }

        // The Point scale is only correct in 24% of the test file provided by the C3D organisation.
        // Due to this we recompute it later on to its true value.
        public static float GetPointScale(FileStream c3dStream)
        {
            byte[] valueBuffer = new byte[4];
            c3dStream.Seek(12, SeekOrigin.Begin);
            c3dStream.ReadExactly(valueBuffer);
            return C3dBytesConvertor.ToFloat(valueBuffer, GetProcessorType(c3dStream));
        }

        public static DataType GetDataType(FileStream fileStream)
        {
            return GetPointScale(fileStream) < 0 ? DataType.FLOAT32 : DataType.INT16;
        }
    }
}
