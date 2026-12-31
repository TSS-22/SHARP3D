using SHARP3D.Model.Data;
using SHARP3D.Model.Parameter;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using System.Text;

namespace SHARP3D.Serialization
{
    internal static class C3dParameterEncoder
    {
        internal static byte[] ParametersToBinaries(C3d c3dObject)
        {

            List<byte> parametersBytes = new List<byte>();
            // Introduction to the parameter section
            parametersBytes.Add(0x00);// Unused/Ignored/Reserved
            parametersBytes.Add(0x00);// Unused/Ignored/Reserved
            parametersBytes.Add(0x00);// Length
            parametersBytes.Add(BitConverter.IsLittleEndian ? (byte)0x54 : (byte)0x56);// Processor. Not sure if SIG/MIPS are a general big Endian. But that's the closest.

            // Groups and Parameters to binary
            int idGroupPoint = 0;
            // Add the groups that are managed and might have been deleted from the parameter pool,
            // either by C3dFile to C3d transition or by incorrect C3D File formatting.
            foreach (string groupName in Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.Keys)
            {
                bool exists = c3dObject.Parameters.Groups.Any(g => g.Name == groupName);

                if (!exists)
                {
                    c3dObject.Parameters.Groups.Add(new C3dParameterGroup
                    (
                        groupName,
                        Sharp3dConstants.ManagedGroupsDescription.GetValueOrDefault(groupName, $"No description provided for group {groupName}."),
                        new List<C3dParameter>(),
                        false
                    ));
                }
            }

            // Just for the sake of cleanness
            c3dObject.Parameters.Groups.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

            // For each Groups
            for (int idGroup = 0; idGroup < c3dObject.Parameters.Groups.Count; idGroup++)
            {
                parametersBytes.AddRange(GroupToBinary(idGroup, c3dObject.Parameters.Groups[idGroup]));

                // Check if groups is one of the constant group that we manage externally
                // if yes, sort that here
                if (c3dObject.Parameters.Groups[idGroup].Name == "ANALOG")
                {
                    parametersBytes.AddRange(ManagedAnalogToBinary(idGroup, c3dObject));
                }
                else if (c3dObject.Parameters.Groups[idGroup].Name == "FORCE_PLATFORM")
                {
                    parametersBytes.AddRange(ManagedForceplateToBinary(idGroup, c3dObject));
                }
                else if (c3dObject.Parameters.Groups[idGroup].Name == "POINT")
                {
                    idGroupPoint = idGroup;
                    parametersBytes.AddRange(ManagedPointToBinary(idGroup, c3dObject));
                }
                else if (c3dObject.Parameters.Groups[idGroup].Name == "TRIAL")
                {
                    // Don't bother till I have the different save options
                    // "ACTUAL_END_FIELD",
                    // "ACTUAL_START_FIELD",
                }

                // Sort the other Parameters of the group
                foreach (C3dParameter parameter in c3dObject.Parameters.Groups[idGroup].Parameters)
                {
                    parametersBytes.AddRange(ParameterToBinary(idGroup, parameter));
                }
            }
            (byte[] dataStartByte, int datastartValue) = DataStartToBinary(idGroupPoint, parametersBytes.Count);
            parametersBytes.AddRange(dataStartByte);

            // IMPORTANT
            // Pads with zero to finish the blocks so it is a multiple of 512 bytes.
            parametersBytes.AddRange(new byte[datastartValue * 512 - parametersBytes.Count]);

            // Put the length of the parameter section in the third byte
            parametersBytes[2] = (byte)datastartValue;

            return parametersBytes.ToArray();
        }

        private static byte[] GroupToBinary(int idGroup, C3dParameterGroup group)
        {
            List<byte> groupByte = new List<byte>();
            ////////////////////////////////
            // GROUP
            // Name Length
            byte[] nameByte = Encoding.ASCII.GetBytes(group.Name);
            groupByte.Add(group.Locked ?
                (byte)-nameByte.Length : (byte)nameByte.Length
                );

            // ID
            groupByte.Add((byte)-(idGroup + 1));

            //Name
            groupByte.AddRange(nameByte);

            // Need to know the Description byte length to compute the value of 
            // PointerToNext
            // And we need to know the description byte array to compute its length
            // :O)

            // Description
            byte[] groupDescription = Encoding.UTF8.GetBytes(group.Description);
            // Description length
            byte groupDescriptionLength = (byte)groupDescription.Length;
            //Pointer to next
            groupByte.AddRange(BitConverter.GetBytes((short)(2 + 1 + groupDescription.Length)));
            groupByte.Add(groupDescriptionLength);
            groupByte.AddRange(groupDescription);

            return groupByte.ToArray();
        }


        private static bool IsAnalogSigned(C3d c3d)
        {
            foreach (C3dAnalogChannel channel in c3d.Data.Analogs)
            {
                foreach(float value in channel.Data)
                {
                    if (value < 0) return true;
                }
            }
            foreach (C3dForceplate forceplate in c3d.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    foreach (float value in channel.Data)
                    {
                        if (value < 0) return true;
                    }       
                }
            }
                
            return false;
        }

        private static byte[] ManagedAnalogToBinary(int idGroup, C3d c3dObject)
        {
            List<byte> parametersBytes = new List<byte>();
            // Check if it is SIGNED or UNSIGNED
            // Need to assert the data too lol
            // What a beautiful file format that is C3D :O)
            bool isAnalogFormatSigned = IsAnalogSigned(c3dObject);

            ////////////////////////////////////
            List<int> bitsValues = new List<int>();
            List<string> analogDescriptions = new List<string>();
            List<float> genScaleValues = new List<float>();
            List<float> ratesValues = new List<float>();
            int analogUsed = 0;
            List<string> analogLabels = new List<string>();
            List<string> analogUnits = new List<string>();
            List<int> analogOffset = new List<int>();
            List<float> analogScale = new List<float>();

            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                bitsValues.Add(channel.Bits);
                analogDescriptions.Add(channel.Description);
                genScaleValues.Add(channel.GeneralScale);
                ratesValues.Add(channel.Rate);
                analogUsed++;
                analogLabels.Add(channel.Label);
                analogUnits.Add(channel.Units);
                analogOffset.Add(channel.Offset);
                analogScale.Add(channel.Scale);

                if (channel.Offset < 0)
                {
                    isAnalogFormatSigned = true;
                }

            }
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    bitsValues.Add(channel.Bits);
                    analogDescriptions.Add(channel.Description);
                    genScaleValues.Add(channel.GeneralScale);
                    ratesValues.Add(channel.Rate);
                    analogUsed++;
                    analogLabels.Add(channel.Label);
                    analogUnits.Add(channel.Units);
                    analogOffset.Add(channel.Offset);
                    analogScale.Add(channel.Scale);

                    if (channel.Offset < 0)
                    {
                        isAnalogFormatSigned = true;
                    }
                }
            }
            // BITS
            parametersBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "BITS",
                    new int[] { bitsValues.Count != 0 ? (int)bitsValues.Average() : 12 },
                    "Describes the analog data sample resolution in bits.",
                    true
                    )
                )
            );
            // ANALOG:GEN_SCALE
            parametersBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "GEN_SCALE",
                    new float[] { genScaleValues.Count != 0 ? genScaleValues.Average() : 1, },
                    "A universal common analog scaling factor for all analog channels.",
                    true
                    )
                )
            );
            // RATE
            parametersBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "RATE",
                    new float[] { ratesValues.Count != 0 ? ratesValues.Average() : 0, },
                    "Stores the sample rate at which the analog data was collected in samples per second.",
                    true
                    )    
                )
            );
            // FORMAT
            parametersBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "FORMAT",
                    isAnalogFormatSigned ? "SIGNED".ToCharArray() : "UNSIGNED".ToCharArray(), // To help be compatible with old shit. Change that in the future
                    "Specifies whether the integer Analog Data and associated integer values Parameters are stored as signed or unsigned 16-bit integer.",
                    true
                    )    
                )
            );
            // USED
            parametersBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "USED",
                    new int[] { analogUsed },
                    "Stores the number of analog channels that are contained within the C3D file.",
                    true
                    )
                )
            );
            // UNITS
            parametersBytes.AddRange(ChunkAndToByte<string>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "UNITS",
                analogUnits,
                "Stores the units of each of the individual analog channels. 255 channels per parameter's instance.",
                false
                ));
            // DESCRIPTION
            parametersBytes.AddRange(ChunkAndToByte<string>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "DESCRIPTIONS",
                analogDescriptions,
                "Stores description of each of the individual analog channels. 255 channels per parameter's instance.",
                false
                ));
            // LABEL
            parametersBytes.AddRange(ChunkAndToByte<string>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "LABELS",
                analogLabels,
                "Stores the unique labels of each of the individual analog channels. 255 channels per parameter's instance.",
                false
                ));
            // OFFSET
            parametersBytes.AddRange(ChunkAndToByte<int>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "OFFSET",
                analogOffset,
                "Stores the unique labels of each of the individual analog channels. 255 channels per parameter's instance.",
                false
                ));
            // SCALE
            parametersBytes.AddRange(ChunkAndToByte<float>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "SCALE",
                analogScale,
                "Stores array of floating-point values that are applied together with the ANALOG:GEN_SCALE parameter value to convert the analog data to physical world values. 255 channels per parameter's instance.",
                false
                ));

            return parametersBytes.ToArray();
        }

        private static byte[] ManagedForceplateToBinary(int idGroup, C3d c3dObject)
        {
            List<byte> parameterBytes = new List<byte>();

            // USED
            int forceplateUsed = c3dObject.Data.Forceplates.Count;
            parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "USED",
                    new int[] { forceplateUsed },
                    "Stores the number of force plateform that are contained within the C3D file.",
                    true
                    )
                )
            );
            if (forceplateUsed <= 0)
            {
                return parameterBytes.ToArray();
            }
            // ZERO
            int[] zeroValues = new int[2];
            zeroValues[0] = c3dObject.Data.Forceplates[0].Zero.Item1 + 1;
            zeroValues[1] = c3dObject.Data.Forceplates[0].Zero.Item2 + 1;
            parameterBytes.AddRange(ParameterToBinary(
                    idGroup,
                    new C3dParameter(
                        c3dObject.Parameters.Groups[idGroup].Name,
                        "ZERO",
                        zeroValues,
                        "Specify the range of 3D data frame numbers that may be used to provide a baseline for the force platform measurements.",
                        false
                    )
                )
            );
            // Rest of the forceplate parameters
            List<float[,]> calmatValues = new List<float[,]>();
            List<float[,]> cornersValues = new List<float[,]>();
            List<int> typeForceplateValues = new List<int>();

            int[,] forceplateChannelValues = new int[c3dObject.Data.Forceplates.Count, 8]; // We default to 8 values, without testing if TYPE-3 plates are present. it should work and is easier.
            int idChannel = 0;
            float[,] originValues = new float[c3dObject.Data.Forceplates.Count, 3];

            for (int i = 0; i < c3dObject.Data.Forceplates.Count; i++)
            {
                calmatValues.Add(c3dObject.Data.Forceplates[i].CalibrationMatrix);
                typeForceplateValues.Add((int)c3dObject.Data.Forceplates[i].Type);

                // Corners
                float[,] tempCorner = new float[3, 4];
                for (int idCorner = 0; idCorner < 4; idCorner++)
                {
                    for (int idAxis = 0; idAxis < 3; idAxis++)
                    {
                        tempCorner[idCorner, idAxis] = c3dObject.Data.Forceplates[i].Corners[idCorner][idAxis];
                    }
                }
                cornersValues.Add(tempCorner);

                // Channels
                for (int j = 0; j < c3dObject.Data.Forceplates[i].Channels.Count; j++)
                {
                    forceplateChannelValues[i, j] = idChannel + 1; // Because C3D is 1 based index
                    idChannel++;
                }
                // Origin
                for (int j = 0; j < 3; j++)
                {
                    originValues[i, j] = c3dObject.Data.Forceplates[i].Origin[j];
                }
            }
            // TYPE
            parameterBytes.AddRange(ParameterToBinary(
                    idGroup,
                    new C3dParameter(
                        c3dObject.Parameters.Groups[idGroup].Name,
                        "TYPE",
                        typeForceplateValues.ToArray(),
                        "Define the type of force platform output expected from each force platform.",
                        false
                    )                    
                )
            );
            // CAL_MAT
            parameterBytes.AddRange(ParameterToBinary(
                    idGroup,
                    new C3dParameter(
                        c3dObject.Parameters.Groups[idGroup].Name,
                        "CAL_MATRIX",
                        calmatValues.ToArray(),
                        "Stores the calibration matrix that enables software applications to correct for cross talk between outputs of the force platform.",
                        false
                    )
                )
            );
            // CORNERS
            parameterBytes.AddRange(ParameterToBinary(
                    idGroup,
                    new C3dParameter(
                        c3dObject.Parameters.Groups[idGroup].Name,
                        "CORNERS",
                        cornersValues.ToArray(),
                        "Stores the locations of the force platform corners in the reference coordinate system, measured in POINT:UNITS.",
                        false
                    )
                )
            );
            // ORIGIN
            parameterBytes.AddRange(ParameterToBinary(
                   idGroup,
                   new C3dParameter(
                        c3dObject.Parameters.Groups[idGroup].Name,
                        "ORIGIN",
                        originValues,
                        "Stores the locations of the force platform origin in the forceplate coordinate system, measured in POINT:UNITS.",
                        false
                    )
                )
            );
            // CHANNEL
            parameterBytes.AddRange(ParameterToBinary(
                    idGroup,
                    new C3dParameter(
                        c3dObject.Parameters.Groups[idGroup].Name,
                        "CHANNEL",
                        forceplateChannelValues,
                    "Stores which analog channels index contain specific force platform data.",
                        false
                    )
                )
            );

            return parameterBytes.ToArray();
        }

        private static byte[] ManagedPointToBinary(int idGroup, C3d c3dObject)
        {
            List<byte> parameterBytes = new List<byte>();

            List<string> pointDescriptions = new List<string>();
            List<string> pointLabels = new List<string>();

            foreach (C3dTrajectory trajectory in c3dObject.Data.Points)
            {
                pointDescriptions.Add(trajectory.Description);
                pointLabels.Add(trajectory.Label);
            }
            // LABEL
            parameterBytes.AddRange(ChunkAndToByte<string>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "LABELS",
                pointLabels,
                "Stores the unique labels of each of the individual analog channels. 255 trajectories per parameter's instance.",
                false
                ));
            // POINT:DESCRIPTIONS[0-9]*
            parameterBytes.AddRange(ChunkAndToByte<string>(
                idGroup,
                c3dObject.Parameters.Groups[idGroup].Name,
                "DESCRIPTIONS",
                pointDescriptions,
                "Stores the unique description of each of the individual trajectory. 255 trajectories per parameter's instance.",
                false
                ));
            // POINT:FRAMES
            parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "FRAMES",
                    c3dObject.Frames > 65535? new float[] { c3dObject.Frames } : new int[] { (int)c3dObject.Frames },
                    "Stores the number of 3D data frames that are recorded in the C3D file.",
                    true
                    )
                )
            );
            // POINT:RATE
            parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "RATE",
                    new float[] { c3dObject.Rate },
                    "Stores the 3D sample rate of the data contained within the C3D file in samples per second.",
                    true
                    )
                )
            );
            // POINT:SCALE
            parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "SCALE",
                    new float[] { c3dObject.GetScaleFactor() },
                    "Stores the scaling factor that is applied to convert each of the signed integer 3D point values into the reference coordinate system values recorded by the POINT:UNITS parameter.",
                    true
                    )
                )
            );
            // POINT:UNITS
            parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "UNITS",
                    c3dObject.Data.Points.Count > 0 ? c3dObject.Data.Points[0].Units.ToCharArray() : "mm".ToCharArray(),
                    "Four-character ASCII parameter that records the physical measurement environment used by the program that created the 3D Point data stored in the C3D file.",
                    true
                    )
                )
            );
            // POINT:USED
            parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    c3dObject.Parameters.Groups[idGroup].Name,
                    "USED",
                    new int[] { c3dObject.Data.Points.Count },
                    "Stores number of 3D marker trajectories recorded within the C3D file.",
                    true
                    )
                )
            );

            return parameterBytes.ToArray();
        }

        private static (byte[], int) DataStartToBinary(int idGroupPoint, int totalParameterByte)
        {
            List<byte> parametersBytes = new List<byte>();
            // Do POINT:DATA_START
            // This is so dumb: this is supposed to be a pointer to the data.
            // But you need to know the parameter block number to know this.
            // But then once you know it... you add another parameter which can fuck up the count...
            // WOW. Big brain time.
            // Do like that retard pointer architecture: precreate and change the value later.
            // IMPORTANT
            // Put the the pointerToNext to zero here, as this is the last parameter
            string datastartName = "DATA_START";
            int datastartNameLength = Encoding.ASCII.GetBytes(datastartName).Length;
            string datastartDescription = "An unsigned 16-bit integer value used as a pointer that points to the first block of the data section. Its value is in blocks (512 bytes).";
            int datastartDescriptionLength = Encoding.UTF8.GetBytes(datastartDescription).Length;

            int datastartByteLength =
                1 // Name Length
                + 1 // ID
                + datastartNameLength // data_start name length
                + 2 // Pointer to next
                + 1 // Data type
                + 1 // Dim number
                + 2 // Data
                + 1 // Description length
                + datastartDescriptionLength;

            int totalParameterBytesLength = datastartByteLength + totalParameterByte;

            int datastartValue = (int)Math.Ceiling(totalParameterBytesLength / (float)512) + 1;

            parametersBytes.Add((byte)-datastartNameLength); // Name length. Negative because POINT:DATA_START is locked
            parametersBytes.Add((byte)(idGroupPoint + 1)); // ID. Related to POINT group
            parametersBytes.AddRange(Encoding.ASCII.GetBytes(datastartName)); // Name
            parametersBytes.AddRange(BitConverter.GetBytes((ushort)0)); // Pointer to next
            parametersBytes.Add(2); // Data type
            parametersBytes.Add(0); // Dimension number
            parametersBytes.AddRange(BitConverter.GetBytes((short)datastartValue));
            parametersBytes.Add((byte)datastartDescriptionLength);
            parametersBytes.AddRange(Encoding.UTF8.GetBytes(datastartDescription));

            return (parametersBytes.ToArray(), datastartValue);
        }

        private static byte[] ChunkAndToByte<T>(
            int idGroup,
            string groupName,
            string parameterName,
            List<T> data,
            string description,
            bool locked = false

            )
        {
            List<byte> parameterBytes = new List<byte>();

            List<T[]> chunkedData = new List<T[]>();
            List<T> bufferData = new List<T>();
            int counterAnalogUnit = 0;
            for (int i = 0; i < data.Count; i++)
            {
                bufferData.Add(data[i]);
                counterAnalogUnit++;

                if (counterAnalogUnit >= 255
                    || i == data.Count - 1 && bufferData.Count > 0
                    )
                {

                    chunkedData.Add(bufferData.ToArray());
                    bufferData = new List<T>();
                    counterAnalogUnit = 0;
                }
            }

            for (int i = 0; i < chunkedData.Count; i++)
            {
                parameterBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                    groupName,
                    i == 0 ? parameterName : $"{parameterName}{i + 1}",
                    chunkedData[i],
                    description,
                    locked
                    )
                ));
            }
            return parameterBytes.ToArray();
        }

        private static byte[] ParameterToBinary(
            int idGroup,
            C3dParameter parameter
            )
        {
            List<byte> parameterBytes = new List<byte>();
            byte[] nameBytes = Encoding.ASCII.GetBytes(parameter.Name);
            // Description
            byte[] parameterDescription = Encoding.UTF8.GetBytes(parameter.Description);
            // Description length
            byte parameterDescriptionLength = (byte)parameterDescription.Length;
            // NEEDED FOR POINTER TO NEXT
            // Same as for the groups, but more complex
            // We need to know everything before we can compute pointer to next
            // (no wonder people don't give a fuck and don't compute it lol)
            // Data type
            sbyte parameterDataType = DataTypeToSByte(parameter.GetDataType(), parameter.Group, parameter.Name);
            // Dimensions number
            byte parameterDimensionsNumber = (byte)parameter.Dimensions.Length;
            // Dimensions Length
            byte[] parameterDimensionsLength = new byte[parameterDimensionsNumber];
            for (int i = 0; i < parameterDimensionsLength.Length; i++)
            {
                parameterDimensionsLength[i] = (byte)parameter.Dimensions[i];
            }
            // Data
            byte[] parameterData = DataToBinary(
                    parameter.Data,
                    parameterDataType,
                    parameter.Group,
                    parameter.Name
                );
            

            // PointerToNext
            int pointerToNext = 2 + 1 + 1 + parameterDimensionsLength.Length + parameterData.Length + 1 + parameterDescription.Length;

            // CREATING THE BYTE ARRAY
            // Name Length
            parameterBytes.Add(parameter.Locked ?
            (byte)-nameBytes.Length : (byte)nameBytes.Length
            );
            // ID
            parameterBytes.Add((byte)(idGroup + 1));
            // Name
            parameterBytes.AddRange(nameBytes);
            // Pointer to next
            parameterBytes.AddRange(BitConverter.GetBytes((ushort)pointerToNext));
            // Type
            parameterBytes.Add((byte)parameterDataType);
            // Dimensions number
            parameterBytes.Add(parameterDimensionsNumber);
            // Dimensions values
            parameterBytes.AddRange(parameterDimensionsLength);
            // Data
            parameterBytes.AddRange(parameterData);
            // Description length
            parameterBytes.Add(parameterDescriptionLength);
            // Description
            parameterBytes.AddRange(parameterDescription);

            return parameterBytes.ToArray();
        }

        private static byte[] DataToBinary(
            Array? data,
            sbyte parameterDataType,
            string groupName,
            string parameterName
            )
        {
            List<byte> parameterData = new List<byte>();
            if (data?.LongLength > 1)
            {
                if (data.LongLength == 1)// If scalar
                {
                    switch (parameterDataType)
                    {
                        case -1: // Char and string
                            parameterData.Add(
                                (byte)(data.GetValue(0) as char? ?? throw new NullReferenceException(""))
                            );
                            break;
                        case 1: // Byte
                            parameterData.Add(
                                data.GetValue(0) as byte? ?? throw new NullReferenceException("")
                            );
                            break;
                        case 2: // Int16
                            parameterData.AddRange(
                                BitConverter.GetBytes(
                                data.GetValue(0) as short? ?? throw new NullReferenceException("")
                                )
                            );
                            break;
                        case 4: // Float
                            parameterData.AddRange(
                                BitConverter.GetBytes(
                                data.GetValue(0) as float? ?? throw new NullReferenceException("")
                                )
                            );
                            break;
                        default:
                            throw new Exception($"Unsupported data type {(C3dParameterDataType)parameterDataType} for parameter {groupName.ToUpper()}:{parameterName.ToUpper()}");
                    }
                }
                else
                {
                    // Flatten the array, so we can just work on one index.
                    Array flattenedData;
                    switch (parameterDataType)
                    {
                        case -1: // Char and string
                            flattenedData = data.Cast<char>().ToArray();
                            break;
                        case 1: // Byte
                            flattenedData = data.Cast<byte>().ToArray();
                            break;
                        case 2: // Int16
                            flattenedData = data.Cast<int>().ToArray();
                            break;
                        case 4: // Float
                            flattenedData = data.Cast<float>().ToArray();
                            break;
                        default:
                            throw new Exception($"Unsupported data type {(C3dParameterDataType)parameterDataType} for parameter {groupName.ToUpper()}:{parameterName.ToUpper()}");
                    }
                    for (int i = 0; i < data.Length; i++)
                    {
                        // Put the datay in bytes
                        switch (parameterDataType)
                        {
                            case -1: // Char and string
                                parameterData.Add(
                                    (byte)(flattenedData.GetValue(i) as char? ?? throw new NullReferenceException(""))
                                );
                                break;
                            case 1: // Byte
                                parameterData.Add(
                                    flattenedData.GetValue(i) as byte? ?? throw new NullReferenceException("")
                                );
                                break;
                            case 2: // Int16
                                parameterData.AddRange(
                                    BitConverter.GetBytes(
                                    (short)(flattenedData.GetValue(i) as int? ?? throw new NullReferenceException(""))
                                    )
                                );
                                break;
                            case 4: // Float
                                parameterData.AddRange(
                                    BitConverter.GetBytes(
                                    flattenedData.GetValue(i) as float? ?? throw new NullReferenceException("")
                                    )
                                );
                                break;
                            default:
                                throw new Exception($"Unsupported data type {(C3dParameterDataType)parameterDataType} for parameter {groupName.ToUpper()}:{parameterName.ToUpper()}");
                        }
                    }
                }
            }
            else // if Data == null or empty
            {
                throw new Exception($"{groupName.ToUpper()}:{parameterName.ToUpper()} data is null or empty.");
            }
            return parameterData.ToArray();
        }

        private static sbyte DataTypeToSByte(
            Type dataType,
            string groupName,
            string parameterName)
        {
            sbyte parameterDataType;
            if (
                dataType == typeof(byte)
                || dataType == typeof(sbyte)
                || dataType == typeof(short)
                || dataType == typeof(ushort)
                )
            {
                parameterDataType = 1;
            }
            else if (
                dataType == typeof(int)
                || dataType == typeof(uint)
                )
            {
                parameterDataType = 2;
            }
            else if (
                dataType == typeof(float)
                || dataType == typeof(double)
                )
            {
                parameterDataType = 4;
            }
            else if (
                dataType == typeof(string)
                || dataType == typeof(char))
            {
                parameterDataType = -1;
            }
            else
            {
                throw new Exception($"Unsupported data type {dataType} for parameter {groupName.ToUpper()}:{parameterName.ToUpper()}");
            }
            return parameterDataType;
        }
    }
}
