using SHARP3D.Decoder;
using SHARP3D.Exceptions;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Model.Parameter;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using System.Text;
using System.Text.RegularExpressions;


namespace SHARP3D.Parser
{
    internal class ParameterParser
    {
        internal void DeleteUneededParametersFromFiles()
        {
            List<C3dParameterGroup> newGroups = new List<C3dParameterGroup>();
            for (int idGroup = 0; idGroup < Groups.Count; idGroup++)
            {
                string[] regexParametersList = new string[] { };
                if (Sharp3dConstants.RegexParameterToDiscardFromC3dFileToC3d.TryGetValue(Groups[idGroup].Name, out regexParametersList))
                {
                    List<C3dParameter> newParameters = new List<C3dParameter>();
                    for (int idParameter = 0; idParameter < Groups[idGroup].Parameters.Count; idParameter++)
                    {
                        bool toKeep = true;
                        foreach (string regexParameter in regexParametersList)
                        {
                            if (Regex.IsMatch(Groups[idGroup].Parameters[idParameter].Name, regexParameter))
                            {
                                toKeep = false;
                                break;
                            }
                        }
                        if (toKeep)
                        {
                            newParameters.Add(Groups[idGroup].Parameters[idParameter]);
                        }
                    }
                    Groups[idGroup].Parameters = newParameters;
                }
            }
        }

        internal int[] GetAnalogOffset(int analogUsed)
        {
            // Some software have the analog offset set as a float.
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

        private static uint GuessAnalogBit(C3dParameterDataType dataType, AnalogFormatFlag analogFormat, int maxAnalogSample)
        {
            // Compute the guesstimate ANALOG:BITS value.
            // This is not a foolproof solution, but it is as best as it will get.
            //Unsigned Integers

            //    12 - bit: 0 to 4,095
            //    13 - bit: 0 to 8,191
            //    14 - bit: 0 to 16,383
            //    15 - bit: 0 to 32,767
            //    16 - bit: 0 to 65,535

            //Signed Integers(Two's Complement)

            //    12 - bit: -2,048 to 2,047
            //    13 - bit: -4,096 to 4,095
            //    14 - bit: -8,192 to 8,191
            //    15 - bit: -16,384 to 16,383
            //    16 - bit: -32,768 to 32,767

            // https://electronics.stackexchange.com/a/163236
            // Due to this we skip the odd bit ADC, for the moment at least. Because 13 bits ADC get flags by our algorithm too often to be normal.
            uint analogBitsGuesstimate = 12;
            switch (dataType)
            {
                case C3dParameterDataType.INT16:
                    switch (analogFormat)
                    {
                        case AnalogFormatFlag.UNSIGNED:
                            if (maxAnalogSample <= 4095)
                            {
                                analogBitsGuesstimate = 12;
                            }
                            //else if (maxAnalogSample <= 8191)
                            //{
                            //    analogBitsGuesstimate = 13;
                            //}
                            else if (maxAnalogSample <= 16383)
                            {
                                analogBitsGuesstimate = 14;
                            }
                            //else if (maxAnalogSample <= 32767)
                            //{
                            //    analogBitsGuesstimate = 15;
                            //}
                            else if (maxAnalogSample <= 65535)
                            {
                                analogBitsGuesstimate = 16;
                            }
                            break;
                        case AnalogFormatFlag.SIGNED:
                            if (maxAnalogSample <= 2047)
                            {
                                analogBitsGuesstimate = 12;
                            }
                            //else if (maxAnalogSample <= 4095)
                            //{
                            //    analogBitsGuesstimate = 13;
                            //}
                            else if (maxAnalogSample <= 8191)
                            {
                                analogBitsGuesstimate = 14;
                            }
                            //else if (maxAnalogSample <= 16383)
                            //{
                            //    analogBitsGuesstimate = 15;
                            //}
                            else if (maxAnalogSample <= 32767)
                            {
                                analogBitsGuesstimate = 16;
                            }
                            break;
                    }
                    break;
                case C3dParameterDataType.FLOAT32:
                    switch (maxAnalogSample)
                    {
                        case >= 0:
                            if (maxAnalogSample <= 4095)
                            {
                                analogBitsGuesstimate = 12;
                            }
                            //else if (maxAnalogSample <= 8191)
                            //{
                            //    analogBitsGuesstimate = 13;
                            //}
                            else if (maxAnalogSample <= 16383)
                            {
                                analogBitsGuesstimate = 14;
                            }
                            //else if (maxAnalogSample <= 32767)
                            //{
                            //    analogBitsGuesstimate = 15;
                            //}
                            else if (maxAnalogSample <= 65535)
                            {
                                analogBitsGuesstimate = 16;
                            }
                            break;

                        case < 0:
                            if (maxAnalogSample <= 2047)
                            {
                                analogBitsGuesstimate = 12;
                            }
                            //else if (maxAnalogSample <= 4095)
                            //{
                            //    analogBitsGuesstimate = 13;
                            //}
                            else if (maxAnalogSample <= 8191)
                            {
                                analogBitsGuesstimate = 14;
                            }
                            //else if (maxAnalogSample <= 16383)
                            //{
                            //    analogBitsGuesstimate = 15;
                            //}
                            else if (maxAnalogSample <= 32767)
                            {
                                analogBitsGuesstimate = 16;
                            }
                            break;
                    }
                    break;
            }
            return analogBitsGuesstimate;
        }


        private static float[] GetCorrectAnalogScales(int analogUsed)
        {
            float[] tempAnalogChannelScale = new float[] { 0f };
            try { tempAnalogChannelScale = GetParameter("analog", "scale").Data as float[] ?? new float[] { 0f }; } catch (ParameterNotFoundException ex) { }

            float[] analogChannelScale;
            if (tempAnalogChannelScale.Length >= analogUsed)
            {
                analogChannelScale = tempAnalogChannelScale.Take(analogUsed).ToArray();
            }
            else // Some files don't have enough ANALOG:SCALE_CHANNEL. They seems to only have 1 as the scale factor, hence we just add 1 for the missing indexes.
            {

                float[] paddedArray = new float[analogUsed];

                // Copy the original values
                Array.Copy(tempAnalogChannelScale, paddedArray, tempAnalogChannelScale.Length);

                // Fill the remaining positions with 1
                for (int i = tempAnalogChannelScale.Length; i < analogUsed; i++)
                {
                    paddedArray[i] = 1f;
                }
                analogChannelScale = paddedArray;
            }

            return analogChannelScale;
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
                        int paramInBatch = param.GetLength(1) >= paramInBatchToDo ? paramInBatchToDo : param.GetLength(1);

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


        internal C3dFileRequiredForceplate GetRequiredParameterForceplate()
        {
            C3dFileRequiredForceplate fileForceplate = new C3dFileRequiredForceplate();

            // FORCE_PLATFORM:USED - DONE
            int forceplateUsed = 0;
            try
            {
                forceplateUsed = GetParameter("force_platform", "used").Data?.GetValue(0) as int? ?? 0;
            }
            catch (ParameterNotFoundException ex)
            {
                Console.Error.WriteLine($"WARNING: Parameter FORCE_PLATFORM:USED not found. No force platform will be assessed. {ex.Message}");
                forceplateUsed = 0;
            }
            fileForceplate.Used = forceplateUsed;
            if (fileForceplate.Used == 0)
            {
                return fileForceplate;
            }

            //FORCE_PLATFORM:TYPE - DONE
            ForceplateType[] forceplateType = new ForceplateType[forceplateUsed];

            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                try
                {
                    forceplateType[idFp] = (ForceplateType)(GetParameter("force_platform", "type").Data?.GetValue(idFp) as int? ??
                        throw new NullReferenceException($"Forceplate {idFp} type was not defined. Defaulting to ForceplateType.UNKOWN."));
                }
                catch (Exception ex) when (
                ex is ParameterNotFoundException
                || ex is IndexOutOfRangeException
                || ex is NullReferenceException)
                {
                    forceplateType[idFp] = ForceplateType.UNKOWN;
                    Console.Error.WriteLine(ex.Message);
                }
            }
            fileForceplate.Type = forceplateType;

            //FORCE_PLATFORM:CAL_MATRIX - DONE
            // We make the assumption that, as FORCE_PLATFORM:CAL_MATRIX is an optional Parameter
            // and in the light of the way it is set in the sample file,
            // we think that CAL_MAT value are only added for TYPE-2 or TYPE-4 force plates.
            // We can't be sure because none of the sample files allows us to check that assumptions.
            // Don't go gentle into that good night.
            List<float[,]> forceplateCalMat = new List<float[,]>();
            int idCalMat = 0;

            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                // Well, a try catch would be nice here
                int calMatColNb = 6;
                int calMatRowNb = 6;

                float[,] calMat = new float[calMatColNb, calMatRowNb];

                if (forceplateType[idFp] == ForceplateType.TYPE_2 || forceplateType[idFp] == ForceplateType.TYPE_4)
                {
                    for (int col = 0; col < calMatColNb; col++)
                    {
                        for (int row = 0; row < calMatRowNb; row++)
                        {
                            float temp = calMat[col, row] = col == row ? 1.0f : 0.0f;
                            try
                            {
                                calMat[col, row] = (float)(GetParameter("force_platform", "cal_matrix").Data?.GetValue(col, row, idCalMat) as float? ??
                                    temp);
                            }
                            catch (ParameterNotFoundException ex)
                            {
                                Console.Error.WriteLine(
                                    $"WARNING: Parameter FORCE_PLATFORM:CAL_MATRIX not found for forceplate {idFp}." +
                                    $" Defaulting to identity matrix. {ex.Message}"
                                    );
                                calMat = ArrayUtils.IdentityMatrix(calMatColNb);
                                goto CalMatNotFound;
                            }
                            catch (ArgumentException ex)
                            {
                                Console.Error.WriteLine(
                                    $"WARNING: Parameter FORCE_PLATFORM:CAL_MATRIX not found for forceplate {idFp}." +
                                    $" Defaulting to identity matrix. {ex.Message}"
                                    );
                                calMat = ArrayUtils.IdentityMatrix(calMatColNb);
                                goto CalMatNotFound;
                            }
                        }
                    }
                    idCalMat++;
                }
                else
                {
                    if (fileForceplate.Type[idFp] == ForceplateType.TYPE_1)
                    {
                        calMat = new float[,] { };
                    }
                    if (fileForceplate.Type[idFp] == ForceplateType.TYPE_3)
                    {
                        calMat = new float[,] { };
                    }
                }

            CalMatNotFound:
                forceplateCalMat.Add(calMat);
            }
            fileForceplate.CalibrationMatrix = forceplateCalMat.ToArray();

            //FORCE_PLATFORM:CORNERS - DONE
            List<float[,]> forceplateCorner = new List<float[,]>();

            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                float[,] cornerData = new float[3, 4];
                for (int idCoor = 0; idCoor < 3; idCoor++)
                {
                    for (int idCorner = 0; idCorner < 4; idCorner++)
                    {
                        try
                        {
                            cornerData[idCoor, idCorner] = (float)(GetParameter("force_platform", "corners").Data?.GetValue(idCoor, idCorner, idFp) as float? ??
                                throw new NullReferenceException($"Axis {idCoor} of Corner {idCorner} not advertised for forceplate {idFp}."));
                        }
                        catch (Exception ex) when (
                            ex is ParameterNotFoundException
                            || ex is IndexOutOfRangeException
                            || ex is NullReferenceException)
                        {
                            cornerData[idCorner, idCoor] = 0;
                            Console.Error.WriteLine($"ERROR: Forceplate {idFp}, CORNER [{idCorner},{idCoor}]. {ex.Message}");
                        }
                    }
                }
                forceplateCorner.Add(cornerData);
            }
            fileForceplate.Corners = forceplateCorner.ToArray();


            //FORCE_PLATEFORM:ORIGIN - DONE
            List<float[]> forceplateOrigin = new List<float[]>();

            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                float[] originData = new float[3];
                for (int idOrigin = 0; idOrigin < 3; idOrigin++)
                {
                    try
                    {
                        originData[idOrigin] = (float)(GetParameter("force_platform", "origin").Data?.GetValue(idOrigin, idFp) as float? ??
                        throw new NullReferenceException($"ORIGIN Axis {idOrigin} of force plate {idFp}."));
                    }
                    catch (Exception ex) when (
                        ex is ParameterNotFoundException
                        || ex is IndexOutOfRangeException
                        || ex is NullReferenceException)
                    {
                        originData[idOrigin] = 0;
                        Console.Error.WriteLine(ex.Message);
                    }
                }
                forceplateOrigin.Add(originData);
            }
            fileForceplate.Origin = forceplateOrigin.ToArray();

            //FORCE_PLATFORM:ZERO - DONE
            (int, int) forceplateZero = (0, 1);
            try
            {
                forceplateZero.Item1 = (int)(GetParameter("force_platform", "zero").Data?.GetValue(0) as int? ?? throw new NullReferenceException($"ZERO beginning frame index error."));
                forceplateZero.Item2 = (int)(GetParameter("force_platform", "zero").Data?.GetValue(1) as int? ?? throw new NullReferenceException($"ZERO last frame index error."));

                if (forceplateZero.Item1 > 0)
                {
                    // We make it so that the index work for most of programming language that start on zero
                    // As C3D first frame is frame 1 and not frame 0.
                    forceplateZero.Item1--;
                    forceplateZero.Item2--;
                }
            }
            catch (Exception ex) when (
                        ex is ParameterNotFoundException
                        || ex is IndexOutOfRangeException
                        || ex is NullReferenceException)
            {
                Console.Error.WriteLine($"WARNING: Parameter FORCE_PLATFORM:ZERO not found or not populated. Defaulting to (0,1). {ex.Message}");
            }
            fileForceplate.Zero = forceplateZero;

            // FORCE_PLATFORM:CHANNEL - DONE
            List<int[]> forceplateChannel = new List<int[]> { };

            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                int nbChannel;
                int[] tempChannel = new int[] { };
                try
                {
                    // Check how much channels we are expecting from the force plate in regards to its TYPE.

                    if (!Sharp3dConstants.ForceplateChannelNumber.TryGetValue(fileForceplate.Type[idFp], out nbChannel))
                    {
                        throw new ParameterNotFoundException($"Channel number or TYPE error for force plate {idFp} while collecting CHANNEL.");
                    }
                    // Initialize the array to store the channels number
                    tempChannel = new int[nbChannel];
                    for (int idChannel = 0; idChannel < nbChannel; idChannel++)
                    {
                        // We add a "-1" because channels are specified starting 1 not 0...
                        // As C3D, just like the frame index, has its index starting 1.
                        tempChannel[idChannel] = (int)(GetParameter("force_platform", "channel").Data?.GetValue(idChannel, idFp) as int? ?? throw new NullReferenceException($"CHANNEL inedx {idChannel} error for force plate {idFp}.")) - 1;
                    }
                    forceplateChannel.Add(tempChannel);
                }
                catch (Exception ex) when (
                            ex is ParameterNotFoundException
                            || ex is IndexOutOfRangeException
                            || ex is NullReferenceException)
                {
                    // We add an empty array for channels.
                    forceplateChannel.Add(tempChannel);
                    Console.Error.WriteLine($"No channels linked to forceplate {idFp}. Bad channel advertisement." +
                        $" Channels advertised before error: {string.Join(", ", tempChannel)}. {ex.Message}");
                }
            }
            fileForceplate.Channel = forceplateChannel.ToArray();


            return fileForceplate;
        }
        internal C3dFileRequiredAnalog GetRequiredParameterAnalog()
        {
            C3dFileRequiredAnalog fileAnalog = new C3dFileRequiredAnalog();

            try
            {
                fileAnalog.Bits = GetParameter("analog", "bits").Data?.GetValue(0) as int? ?? 12;
                // Because ANALOG:BITS is not always defined. It needs to be "guesstimated".
                //https://tss-22.github.io/SHARP3D/c3d_docs/parameters/required/analog/analog-bits.html
                if (Analog.Bits <= 0)
                {
                    Analog.Bits = ParameterDecoder.ComputeAnalogBit();
                }
            }
            catch (ParameterNotFoundException ex)
            {
                Console.Error.WriteLine($"WARNING: {ex.Message}. Rebuilding from heuristic. See https://tss-22.github.io/SHARP3D/c3d_docs/parameters/required/analog/analog-bits.html.");
                fileAnalog.Bits = 0;
            }
            catch (IndexOutOfRangeException ex)
            {
                //Sample05 has empty ANALOG:BITS
                fileAnalog.Bits = 12;
            }

            fileAnalog.GeneralScale = GetAnalogGeneralScale();
            fileAnalog.Rate = GetAnalogRate();
            fileAnalog.Used = GetAnalogUsed();
            fileAnalog.ChannelScale = GetAnalogScales(fileAnalog.Used);
            fileAnalog.Offset = GetAnalogOffset(fileAnalog.Used, GetAnalogFormat());
            fileAnalog.Labels = GetXParameters(fileAnalog.Used, "analog", "labels");
            fileAnalog.Descriptions = GetXParameters(fileAnalog.Used, "analog", "descriptions");
            fileAnalog.Units = GetXParameters(fileAnalog.Used, "analog", "units");
            fileAnalog.AnalogframePerFrame = GetAnalogframesPerFrame(Header.Rate3dFrame, GetAnalogRate()); ;
            return fileAnalog;
        }

        internal C3dFileRequiredPoint GetRequiredParameterPoint(int analogUsed, float analogRate)
        {
            C3dFileRequiredPoint filePoint = new C3dFileRequiredPoint();

            filePoint.Frames = GetFrame();
            filePoint.Rate = GetParameter("point", "rate").Data?.GetValue(0) as float? ?? 0f;
            filePoint.Scale = Header.ScaleFactor;

            // See GetRightAmountMarkerPerFrame. Simple answer: some people fucked up and now we have to go through hoops to make it work reliably.
            int markersPerFrame = GetParameter("point", "used").Data?.GetValue(0) as int? ?? 0;
            filePoint.Used = GetRightAmountMarkerPerFrame(
                filePoint.Frames,
                analogUsed,
                GetAnalogframesPerFrame(filePoint.Rate, analogRate),
                    Header.MarkersPerFrame,
                    markersPerFrame,
                    Header.PointerToDataSection,
                    Info.FileLength,
                    Info.DataTypeFile
                    );
            filePoint.Labels = GetXParameters(filePoint.Used, "point", "labels");
            filePoint.Descriptions = GetXParameters(filePoint.Used, "point", "descriptions");
            try
            {
                char[]? tempUnits = GetParameter("point", "units").Data as char[];
                if (tempUnits == null)
                {
                    throw new ParameterNotFoundException("POINT:UNITS is not populated.");
                }
                else
                {
                    filePoint.Units = new string(tempUnits).Trim().TrimEnd('\0');
                }
            }
            catch (ParameterNotFoundException ex)
            {
                Console.Error.WriteLine($"WARNING: {ex.Message}. Defaulting to default C3D Point units: 'mm'");
                filePoint.Units = "mm";
            }


            return filePoint;
        }
    }
}
