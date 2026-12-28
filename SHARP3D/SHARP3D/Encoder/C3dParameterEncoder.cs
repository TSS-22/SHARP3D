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
                parametersBytes.AddRange(GroupToBinary(c3dObject.Parameters.Groups[idGroup]), idGroup);

                // Check if groups is one of the constant group that we manage externally
                // if yes, sort that here
                if (c3dObject.Parameters.Groups[idGroup].Name == "ANALOG")
                {
                    parametersBytes.AddRange(ManagedAnalogToBinary());
                }
                else if (c3dObject.Parameters.Groups[idGroup].Name == "FORCE_PLATFORM")
                {
                    parametersBytes.AddRange(ManagedForceplateToBinary());
                }
                else if (c3dObject.Parameters.Groups[idGroup].Name == "POINT")
                {
                    parametersBytes.AddRange(ManagedPointToBinary());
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

        private static byte[] GroupToBinary(C3dParameterGroup group, int idGroup)
        {
            List<byte> groupByte = new List<byte>();
            ////////////////////////////////
            // GROUP
            // Name Length
            groupByte.Add(group.Locked ?
                (byte)-group.Name.Length : (byte)group.Name.Length
                );

            // ID
            groupByte.Add((byte)-(idGroup + 1));

            //Name
            groupByte.AddRange(Encoding.ASCII.GetBytes(group.Name));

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

        private static byte[] ManagedAnalogToBinary(C3d c3dObject)
        {
            List<byte> parametersBytes = new List<byte>();
            // Check if it is SIGNED or UNSIGNED
            // Need to assert the data too lol
            // What a beautiful file format that is C3D :O)
            bool isAnalogFormatSigned = false;

            // Check if descaled analog data have value out of bound.
            // Nice optimization, but can be fucked doing more at the time with yet another FUBAR Feature from C3D
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                foreach (float value in channel.Data)
                {
                    if (value < 0)
                    {
                        isAnalogFormatSigned = true;
                        break;
                    }
                }
            }
            if (!isAnalogFormatSigned)
            {
                foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
                {
                    foreach (C3dAnalogChannel channel in forceplate.Channels)
                    {
                        foreach (float value in channel.Data)
                        {
                            if (value < 0)
                            {
                                isAnalogFormatSigned = true;
                                break;
                            }
                        }
                    }
                    if (isAnalogFormatSigned)
                    {
                        break;
                    }
                }
            }
            ////////////////////////////////////
            // ANALOG:BITS
            List<int> bitsValues = new List<int>();
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                bitsValues.Add(channel.Bits);
            }
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                for (int i = 0; i < forceplate.Channels.Count; i++)
                {
                    bitsValues.Add(forceplate.Channels[i].Bits);
                }
            }
            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "BITS",
                "Describes the analog data sample resolution in bits.",
                bitsValues.Count != 0 ? (int)bitsValues.Average() : 12,
                true
            ));
            ///////////////////////////////////
            // ANALOG:DESCRIPTIONS[0-9]*
            List<string> analogDescriptions = new List<string>();
            // Start with the forceplate channels
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    analogDescriptions.Add(channel.Description);
                }
            }
            // Get the rest of the channels
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                analogDescriptions.Add(channel.Description);
            }

            // Put the description array into 255 string batch
            List<string[]> finalAnalogDescription = new List<string[]>();
            List<string> bufferAnalogDescriptions = new List<string>();
            int counterAnalogDescription = 0;
            for (int i = 0; i < analogDescriptions.Count; i++)
            {
                bufferAnalogDescriptions.Add(analogDescriptions[i]);
                counterAnalogDescription++;

                if (counterAnalogDescription >= 255
                    || i == analogDescriptions.Count - 1 && bufferAnalogDescriptions.Count > 0
                    )
                {
                    finalAnalogDescription.Add(bufferAnalogDescriptions.ToArray());
                    bufferAnalogDescriptions = new List<string>();
                    counterAnalogDescription = 0;
                }
            }

            for (int i = 0; i < finalAnalogDescription.Count; i++)
            {
                parametersBytes.AddRange(Parameter2DStringToBinary(
                idGroup,
                i == 0 ? "DESCRIPTIONS" : $"DESCRIPTIONS{i + 1}",
                $"Stores documentation about each of the individual analog channels from analog channel id {i * 255}, to id{i * 255 + finalAnalogDescription[i].Length}.",
                finalAnalogDescription[i]
                ));
            }

            //////////////////////////////////////
            // ANALOG:GEN_SCALE
            List<float> genScaleValues = new List<float>();
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                genScaleValues.Add(channel.GeneralScale);
            }
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                for (int i = 0; i < forceplate.Channels.Count; i++)
                {
                    genScaleValues.Add(forceplate.Channels[i].GeneralScale);
                }
            }
            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "GEN_SCALE",
                "A universal common analog scaling factor for all analog channels.",
                genScaleValues.Count != 0 ? genScaleValues.Average() : 1,
                true
            ));
            ////////////////////////////////////////
            // ANALOG:LABELS[0-9]*
            List<string> analogLabels = new List<string>();
            // Start with the forceplate channels
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    analogLabels.Add(channel.Label);
                }
            }
            // Get the rest of the channels
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                analogLabels.Add(channel.Label);
            }

            // Put the labels array into 255 batch
            List<string[]> finalAnalogLabels = new List<string[]>();
            List<string> bufferAnalogLabels = new List<string>();
            int counterAnalogLabel = 0;
            for (int i = 0; i < analogLabels.Count; i++)
            {
                bufferAnalogLabels.Add(analogLabels[i]);
                counterAnalogLabel++;

                if (counterAnalogLabel >= 255
                    || i == analogLabels.Count - 1 && bufferAnalogLabels.Count > 0
                    )
                {
                    finalAnalogLabels.Add(bufferAnalogLabels.ToArray());
                    bufferAnalogLabels = new List<string>();
                    counterAnalogLabel = 0;
                }
            }

            for (int i = 0; i < finalAnalogLabels.Count; i++)
            {
                parametersBytes.AddRange(Parameter2DStringToBinary(
                idGroup,
                i == 0 ? "LABELS" : $"LABELS{i + 1}",
                $"Stores the unique labels of each of the individual analog channels from analog channel id {i * 255}, to id{i * 255 + finalAnalogLabels[i].Length}.",
                finalAnalogLabels[i],
                StringFormatting.ASCII
                ));
            }

            ////////////////////////////////
            // ANALOG:OFFSET[0-9]*
            int counter = 0;
            List<int[]> analogOffsetArrays = new List<int[]>();
            List<int> bufferOffset = new List<int>();

            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    if (channel.Offset < 0)
                    {
                        isAnalogFormatSigned = true;
                    }
                    bufferOffset.Add(channel.Offset);
                    counter++;
                    if (counter >= 255)
                    {
                        analogOffsetArrays.Add(bufferOffset.ToArray());
                        bufferOffset = new List<int>();
                        counter = 0;
                    }
                }
            }
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                if (channel.Offset < 0)
                {
                    isAnalogFormatSigned = true;
                }
                bufferOffset.Add(channel.Offset);
                counter++;
                if (counter >= 255)
                {
                    analogOffsetArrays.Add(bufferOffset.ToArray());
                    bufferOffset = new List<int>();
                    counter = 0;
                }
            }
            if (bufferOffset.Count > 0)
            {
                analogOffsetArrays.Add(bufferOffset.ToArray());
            }
            for (int i = 0; i < analogOffsetArrays.Count; i++)
            {
                parametersBytes.AddRange(Parameter1DArrayToBinary(
                    idGroup,
                    i == 0 ? "OFFSET" : $"OFFSET{i + 1}",
                    $"Store array of integer values that are subtracted from each analog measurement before the individual ANALOG:SCALE scaling factors are applied. From analog channel id{i * 255}, to id {i * 255 + analogOffsetArrays[i].Length}.",
                    analogOffsetArrays[i],
                    false
                    ));
            }

            ///////////////////////////////
            // ANALOG:RATE
            List<float> ratesValues = new List<float>();
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                for (int i = 0; i < forceplate.Channels.Count; i++)
                {
                    if (forceplate.Channels[i].Rate < 0)
                    {
                        isAnalogFormatSigned = true;
                    }
                    ratesValues.Add(forceplate.Channels[i].Rate);
                }
            }
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                if (channel.Rate < 0)
                {
                    isAnalogFormatSigned = true;
                }
                ratesValues.Add(channel.Rate);
            }

            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "RATE",
                "Stores the sample rate at which the analog data was collected in samples per second.",
                ratesValues.Count != 0 ? ratesValues.Average() : 0,
                true
            ));

            /////////////////////////////////////
            // ANALOG:SCALE[0-9]*
            int counterScale = 0;
            List<float[]> analogScaleArrays = new List<float[]>();
            List<float> bufferScale = new List<float>();

            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    bufferScale.Add(channel.Scale);
                    counterScale++;
                    if (counterScale >= 255)
                    {
                        analogScaleArrays.Add(bufferScale.ToArray());
                        bufferScale = new List<float>();
                        counterScale = 0;
                    }
                }
            }

            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                bufferScale.Add(channel.Scale);
                counterScale++;
                if (counterScale >= 255)
                {
                    analogScaleArrays.Add(bufferScale.ToArray());
                    bufferScale = new List<float>();
                    counter = 0;
                }
            }
            if (bufferScale.Count > 0)
            {
                analogScaleArrays.Add(bufferScale.ToArray());
            }
            for (int i = 0; i < analogScaleArrays.Count; i++)
            {
                parametersBytes.AddRange(Parameter1DArrayToBinary(
                    idGroup,
                    i == 0 ? "SCALE" : $"SCALE{i + 1}",
                    $"Stores array of floating-point values that are applied together with the ANALOG:GEN_SCALE parameter value to convert the analog data to physical world values.From analog channel id{i * 255}, to id {i * 255 + analogScaleArrays[i].Length}.",
                    analogScaleArrays[i],
                    true
                    ));
            }

            //////////////////////////////////////
            // ANALOG:UNITS[0-9]*
            List<string> analogUnits = new List<string>();
            // Start with the forceplate channels
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                foreach (C3dAnalogChannel channel in forceplate.Channels)
                {
                    analogUnits.Add(channel.Units);
                }
            }
            // Get the rest of the channels
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                analogUnits.Add(channel.Units);
            }

            // Put the units array into 255 batch
            List<string[]> finalAnalogUnits = new List<string[]>();
            List<string> bufferAnalogUnits = new List<string>();
            int counterAnalogUnit = 0;
            for (int i = 0; i < analogUnits.Count; i++)
            {
                bufferAnalogUnits.Add(analogUnits[i]);
                counterAnalogUnit++;

                if (counterAnalogUnit >= 255
                    || i == analogUnits.Count - 1 && bufferAnalogUnits.Count > 0
                    )
                {

                    finalAnalogUnits.Add(bufferAnalogUnits.ToArray());
                    bufferAnalogUnits = new List<string>();
                    counterAnalogUnit = 0;
                }
            }

            for (int i = 0; i < finalAnalogUnits.Count; i++)
            {
                parametersBytes.AddRange(Parameter2DStringToBinary(
                idGroup,
                i == 0 ? "UNITS" : $"UNITS{i + 1}",
                $"Stores the units of each of the individual analog channels from analog channel id {i * 255}, to id{i * 255 + finalAnalogUnits[i].Length}.",
                finalAnalogUnits[i]
                ));
            }

            ////////////////////////////////////
            // ANALOG:FORMAT                    
            parametersBytes.AddRange(ParameterMonoStringToBinary(
                idGroup,
                "FORMAT",
                "Specifies whether the integer Analog Data and associated integer values Parameters are stored as signed or unsigned 16-bit integer.",
                isAnalogFormatSigned ? "SIGNED" : "UNSIGNED", // To help be compatible with old shit. Change that in the future
                true
                ));

            /////////////////////////////////////////
            // ANALOG:USED
            int analogUsed = 0;
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                for (int i = 0; i < forceplate.Channels.Count; i++)
                {
                    analogUsed++;
                }
            }
            foreach (C3dAnalogChannel channel in c3dObject.Data.Analogs)
            {
                analogUsed++;
            }
            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "USED",
                "Stores the number of analog channels that are contained within the C3D file.",
                analogUsed,
                true
            ));

            return parametersBytes.ToArray();
        }

        private static byte[] ManagedForceplateToBinary()
        {
            ////////////////////////////////////////
            // FORCE_PLATFORM:USED
            int forceplateUsed = 0;
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                forceplateUsed++;
            }
            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "USED",
                "Stores the number of force plateform that are contained within the C3D file.",
                forceplateUsed,
                true
            ));

            /////////////////////////////////
            // FORCE_PLATFORM:CAL_MATRIX
            if (forceplateUsed != 0)
            {
                List<float[,]> calmatValues = new List<float[,]>();
                foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
                {
                    calmatValues.Add(forceplate.CalibrationMatrix);
                }
                parametersBytes.AddRange(Parameter3DArrayToBinary(
                    idGroup,
                    "CAL_MATRIX",
                    "Stores the calibration matrix that enables software applications to correct for cross talk between outputs of the force platform.",
                    calmatValues.ToArray(),
                    false
                    ));


                /////////////////////////////////////
                // FORCE_PLATFORM:CORNERS
                List<float[,]> cornersValues = new List<float[,]>();
                foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
                {
                    float[,] tempCorner = new float[3, 4];
                    for (int idCorner = 0; idCorner < 4; idCorner++)
                    {
                        for (int idAxis = 0; idAxis < 3; idAxis++)
                        {
                            tempCorner[idCorner, idAxis] = forceplate.Corners[idCorner][idAxis];
                        }
                    }
                    cornersValues.Add(tempCorner);
                }
                parametersBytes.AddRange(Parameter3DArrayToBinary(
                    idGroup,
                    "CORNERS",
                    "Stores the locations of the force platform corners in the reference coordinate system, measured in POINT:UNITS.",
                    cornersValues.ToArray(),
                    false
                    ));
                //////////////////////////////
                // FORCE_PLATFORM:CHANNEL
                int[,] forceplateChannelValues = new int[c3dObject.Data.Forceplates.Count, 8]; // We default to 8 values, without testing if TYPE-3 plates are present. it should work and is easier.
                int idChannel = 0;
                for (int i = 0; i < c3dObject.Data.Forceplates.Count; i++)
                {
                    for (int j = 0; j < c3dObject.Data.Forceplates[i].Channels.Count; j++)
                    {
                        forceplateChannelValues[i, j] = idChannel + 1; // Because C3D is 1 based index
                        idChannel++;
                    }
                }
                parametersBytes.AddRange(Parameter2DArrayToBinary(
                    idGroup,
                    "CHANNEL",
                    "Stores which analog channels index contain specific force platform data.",
                    forceplateChannelValues,
                    false
                    ));
                ////////////////////////////////
                // FORCE_PLATFORM:ORIGIN
                float[,] originValues = new float[c3dObject.Data.Forceplates.Count, 3];
                for (int i = 0; i < c3dObject.Data.Forceplates.Count; i++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        originValues[i, j] = c3dObject.Data.Forceplates[i].Origin[j];
                    }
                }
                parametersBytes.AddRange(Parameter2DArrayToBinary(
                    idGroup,
                    "ORIGIN",
                    "Stores the locations of the force platform corners in the reference coordinate system, measured in POINT:UNITS.",
                    originValues,
                    false
                    ));
                ///////////////////////////////////
                // FORCE_PLATFORM:TYPE
                List<int> typeForceplateValues = new List<int>();
                foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
                {
                    typeForceplateValues.Add((int)forceplate.Type);
                }
                parametersBytes.AddRange(Parameter1DArrayToBinary(
                    idGroup,
                    "TYPE",
                    "Define the type of force platform output expected from each force platform.",
                    typeForceplateValues.ToArray(),
                    false
                    ));

                ///////////////////////////
                // FORCE_PLATFORM:ZERO
                int[] zeroValues = new int[2];
                foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
                {
                    zeroValues[0] = forceplate.Zero.Item1 + 1;
                    zeroValues[1] = forceplate.Zero.Item2 + 1;
                }
                parametersBytes.AddRange(Parameter1DArrayToBinary(
                    idGroup,
                    "ZERO",
                    "Specify the range of 3D data frame numbers that may be used to provide a baseline for the force platform measurements.",
                    zeroValues,
                    false
                    ));
            }
        }

        private static byte[] ManagedPointToBinary()
        {
            idGroupPoint = idGroup;
            /////////////////////////////////////////////////
            // POINT:DESCRIPTIONS[0-9]*
            List<string> pointDescriptions = new List<string>();

            foreach (C3dTrajectory trajectory in c3dObject.Data.Points)
            {
                pointDescriptions.Add(trajectory.Description);
            }

            // Put the description array into 255 batch mode
            List<string[]> finalPointDescriptions = new List<string[]>();
            List<string> bufferPointDescriptions = new List<string>();
            int counterPointDescription = 0;
            for (int i = 0; i < pointDescriptions.Count; i++)
            {
                bufferPointDescriptions.Add(pointDescriptions[i]);
                counterPointDescription++;

                if (counterPointDescription >= 255
                    || i == pointDescriptions.Count - 1 && bufferPointDescriptions.Count > 0
                    )
                {
                    finalPointDescriptions.Add(bufferPointDescriptions.ToArray());
                    bufferPointDescriptions = new List<string>();
                    counterPointDescription = 0;
                }
            }

            for (int i = 0; i < finalPointDescriptions.Count; i++)
            {
                parametersBytes.AddRange(Parameter2DStringToBinary(
                idGroup,
                i == 0 ? "DESCRIPTIONS" : $"DESCRIPTIONS{i + 1}",
                $"Stores documentation about each of the individual 3D Point Trajectories from trajectory id {i * 255}, to id{i * 255 + finalPointDescriptions[i].Length}.",
                finalPointDescriptions[i]
                ));
            }
            ////////////////////////////////
            // POINT:FRAMES
            if (c3dObject.Frames > 65535)
            {
                parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "FRAMES",
                "Stores the number of 3D data frames that are recorded in the C3D file.",
                (float)c3dObject.Frames,
                true
            ));
            }
            else
            {
                parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "FRAMES",
                "Stores the number of 3D data frames that are recorded in the C3D file.",
                c3dObject.Frames,
                true
                ));
            }

            //////////////////////////////
            // POINT:LABELS[0-9]*
            List<string> pointLabels = new List<string>();
            // Get the rest of the channels
            foreach (C3dTrajectory trajectory in c3dObject.Data.Points)
            {
                pointLabels.Add(trajectory.Label);
            }

            // Put the labels array into 255 batch mode
            List<string[]> finalPointLabels = new List<string[]>();
            List<string> bufferPointLabels = new List<string>();
            int counterPointLabel = 0;
            for (int i = 0; i < pointLabels.Count; i++)
            {
                bufferPointLabels.Add(pointLabels[i]);
                counterPointLabel++;

                if (counterPointLabel >= 255
                    || i == pointLabels.Count - 1 && bufferPointLabels.Count > 0
                    )
                {

                    finalPointLabels.Add(bufferPointLabels.ToArray());
                    bufferPointLabels = new List<string>();
                    counterPointLabel = 0;
                }
            }

            for (int i = 0; i < finalPointLabels.Count; i++)
            {
                parametersBytes.AddRange(Parameter2DStringToBinary(
                idGroup,
                i == 0 ? "LABELS" : $"LABELS{i + 1}",
                $"Stores the unique labels of each of the individual 3D Points Trajectories. From trajectory id {i * 255}, to id{i * 255 + finalPointLabels[i].Length}.",
                finalPointLabels[i],
                StringFormatting.ASCII
                ));
            }
            // "LONG_FRAMES", Don't bother till I have the different save options
            //////////////////////////////////
            // POINT:RATE
            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "RATE",
                "Stores the 3D sample rate of the data contained within the C3D file in samples per second.",
                c3dObject.Rate,
                true
            ));
            ///////////////////////////////
            // POINT:SCALE
            parametersBytes.AddRange(ParameterScalarToBinary(
                idGroup,
                "SCALE",
                "Stores the scaling factor that is applied to convert each of the signed integer 3D point values into the reference coordinate system values recorded by the POINT:UNITS parameter.",
                c3dObject.GetScaleFactor(),
                true
            ));
            //////////////////////////////
            // POINT:UNITS
            parametersBytes.AddRange(ParameterMonoStringToBinary(
                idGroup,
                "UNITS",
                "four-character ASCII parameter that records the physical measurement environment used by the program that created the 3D Point data stored in the C3D file.",
                c3dObject.Data.Points.Count > 0 ? c3dObject.Data.Points[0].Units : "mm",
                true
                ));
            /////////////////////////////
            // POINT:USED
            parametersBytes.AddRange(ParameterToBinary(
                idGroup,
                new C3dParameter(
                c3dObject.Parameters.Groups[idGroup].Name,
                "USED",
                new int[] { c3dObject.Data.Points.Count },
                "Stores number of 3D marker trajectories recorded within the C3D file.",
                true
                )
            ));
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
