using SHARP3D.Exceptions;
using SHARP3D.IO.Parameter.General;
using SHARP3D.IO.Parameter.Required;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using System.Numerics;
using System.Text;


namespace SHARP3D.Parser
{
    internal static class ParameterParser
    {

        internal static int[] GetAnalogOffset(C3dFile c3dFile)
        {
            // Some software have the analog offset set as a float.
            int[] analogOffset = new int[c3dFile.Analogs.Count];
            C3dFileParameter? parameterOffset = c3dFile.Parameters.TryGetParameter("analog", "offset");

            int[] tempAnalogOffset = new int[] { };
            if (parameterOffset != null)
            {
                tempAnalogOffset = c3dFile.Parameters.TryGetParameter("analog", "offset")?.Data?
                .OfType<object>()
                .Select(obj => Convert.ToInt32(obj))
                .ToArray() ?? Array.Empty<int>();
            }
            
            for(int idChannel = 0; idChannel < analogOffset.Length; idChannel++)
            {
                if(idChannel < tempAnalogOffset.Length)
                {
                    analogOffset[idChannel] = tempAnalogOffset[idChannel];
                }
            }

            return analogOffset;
        }

        private static int GuessAnalogBit(C3dParameterDataType dataType, AnalogFormatFlag analogFormat, long maxAnalogSample)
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
            int analogBitsGuesstimate = 12;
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


        private static float[] GetCorrectAnalogScales(C3dFile c3dFile)
        {
            float[] analogChannelScale = new float[c3dFile.Analogs.Count];
            float[] tempAnalogChannelScale = new float[] { } ;
            C3dFileParameter? parameterAnalogScale = c3dFile.Parameters.TryGetParameter("analog", "scale");
            if (parameterAnalogScale != null) 
            {
                tempAnalogChannelScale = parameterAnalogScale.Data as float[] ?? new float[0];
            }

            for(int idChannel = 0; idChannel < analogChannelScale.Length; idChannel++)
            {
                if(idChannel < tempAnalogChannelScale.Length)
                {
                    analogChannelScale[idChannel] = tempAnalogChannelScale[idChannel];
                }
                else
                {
                    analogChannelScale[idChannel] = 1.0f;
                }
            }

            return analogChannelScale;
        }

        internal static string[] GetXParameters(C3dFile c3dFile, int used, string group, string parameter)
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
                    char[,]? param = c3dFile.Parameters.TryGetParameter(group, parameterName).Data as char[,];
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
            }
            return parameterValue;
        }


        internal static C3dRequiredForceplate GetRequiredParameterForceplate(C3dFile c3dFile)
        {
            C3dRequiredForceplate fileForceplate = new C3dRequiredForceplate();

            // FORCE_PLATFORM:USED
            C3dFileParameter? parameter = c3dFile.Parameters.TryGetParameter("force_platform", "used");
            if(parameter != null)
            {
                fileForceplate.Used = parameter.Data?.GetValue(0) as int? ?? 0;
            }
            if (fileForceplate.Used == 0)
            {
                Console.WriteLine("WARNING: No forceplate to assess.");
                return new C3dRequiredForceplate();
            }

            //FORCE_PLATFORM:TYPE
            ForceplateType[] forceplateType = new ForceplateType[fileForceplate.Used];
            parameter = c3dFile.Parameters.TryGetParameter("force_platform", "type");
            if (parameter == null) 
            {
                Console.WriteLine("WARNING: FORCEPLATE:TYPE could not be found.");
            }
            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                if (parameter != null)
                {
                    forceplateType[idFp] = (ForceplateType)(parameter.Data?.GetValue(idFp) as int? ?? -1);
                }
                else
                {
                    forceplateType[idFp] = ForceplateType.UNKOWN;
                }
            }
            fileForceplate.Type = forceplateType;

            // FORCE_PLATFORM:CHANNEL
            List<int[]> forceplateChannel = new List<int[]> { };
            parameter = c3dFile.Parameters.TryGetParameter("force_platform", "channel");
            if (parameter == null)
            {
                Console.WriteLine("WARNING: FORCEPLATE:CHANNEL could not be found.");
                return new C3dRequiredForceplate();
            }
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
                        tempChannel[idChannel] = (int)(parameter.Data?.GetValue(idChannel, idFp) as int? ?? throw new NullReferenceException($"CHANNEL inedx {idChannel} error for force plate {idFp}.")) - 1;
                    }
                    forceplateChannel.Add(tempChannel);
                }
                catch (Exception ex) when (
                            ex is ParameterNotFoundException
                            || ex is IndexOutOfRangeException
                            || ex is NullReferenceException)
                {
                    // We add an empty array for channels.
                    Console.Error.WriteLine($"No channels linked to forceplate {idFp}. Bad channel advertisement." +
                        $" Channels advertised before error: {string.Join(", ", tempChannel)}. {ex.Message}");
                    return new C3dRequiredForceplate();
                }
            }
            fileForceplate.Channel = forceplateChannel;

            //FORCE_PLATFORM:CAL_MATRIX
            // We make the assumption that, as FORCE_PLATFORM:CAL_MATRIX is an optional Parameter
            // and in the light of the way it is set in the sample file,
            // we think that CAL_MAT value are only added for TYPE-2 or TYPE-4 force plates.
            // We can't be sure because none of the sample files allows us to check that assumptions.
            // Don't go gentle into that good night.
            List<float[,]> forceplateCalMat = new List<float[,]>();
            int idCalMat = 0;
            parameter = c3dFile.Parameters.TryGetParameter("force_platform", "cal_matrix");
            if (parameter == null)
            {
                Console.WriteLine("WARNING: FORCEPLATE:CAL_MATRIX could not be found.");
            }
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
                            
                            calMat[col, row] = (float)(parameter?.Data?.GetValue(col, row, idCalMat) as float? ?? temp);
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
                forceplateCalMat.Add(calMat);
            }
            fileForceplate.CalibrationMatrix = forceplateCalMat.ToArray();

            //FORCE_PLATFORM:CORNERS
            List<Vector3[]> forceplateCorner = new List<Vector3[]>();
            parameter = c3dFile.Parameters.TryGetParameter("force_platform", "corners");
            if (parameter == null)
            {
                Console.WriteLine("WARNING: FORCEPLATE:CORNERS could not be found.");
            }
            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                Vector3[] cornerData = new Vector3[4];
                for (int idCoor = 0; idCoor < 3; idCoor++)
                {
                    for (int idCorner = 0; idCorner < 4; idCorner++)
                    {
                        if (parameter != null)
                        {
                            cornerData[idCorner][idCoor] = parameter.Data?.GetValue(idCoor, idCorner, idFp) as float? ?? 0.0f;
                        }
                        else
                        {
                            cornerData[idCorner][idCoor] = 0.0f;
                        }
                    }
                }
                forceplateCorner.Add(cornerData);
            }
            fileForceplate.Corners = forceplateCorner;


            //FORCE_PLATEFORM:ORIGIN - DONE
            List<Vector3> forceplateOrigin = new List<Vector3>();
            parameter = c3dFile.Parameters.TryGetParameter("force_platform", "origin");
            if (parameter == null)
            {
                Console.WriteLine("WARNING: FORCEPLATE:ORIGIN could not be found.");
            }
            for (int idFp = 0; idFp < fileForceplate.Used; idFp++)
            {
                Vector3 originData = new Vector3();
                for (int idCoor = 0; idCoor < 3; idCoor++)
                {
                    if(parameter != null)
                    {
                        originData[idCoor] = parameter.Data?.GetValue(idCoor, idFp) as float? ?? 0.0f;
                    }
                    else
                    {
                        originData[idCoor] = 0.0f;
                    }
                }
                forceplateOrigin.Add(originData);
            }
            fileForceplate.Origin = forceplateOrigin;

            //FORCE_PLATFORM:ZERO - DONE
            (int Start, int Stop) forceplateZero = (0, 1);
            parameter = c3dFile.Parameters.TryGetParameter("force_platform", "zero");
            if (parameter == null)
            {
                Console.WriteLine("WARNING: FORCEPLATE:ZERO could not be found.");
            }
            else
            {
                forceplateZero.Start = parameter.Data?.GetValue(0) as int? ?? 0;
                forceplateZero.Stop = parameter.Data?.GetValue(0) as int? ?? 1;
                if (forceplateZero.Item1 > 0)
                {
                    // We make it so that the index work for most of programming language that start on zero
                    // As C3D first frame is frame 1 and not frame 0.
                    forceplateZero.Item1--;
                    forceplateZero.Item2--;
                }
            }
            fileForceplate.Zero = forceplateZero;

            


            return fileForceplate;
        }

        internal static C3dRequiredAnalog GetRequiredParameterAnalog(C3dFile c3dFile)
        {
            C3dRequiredAnalog fileAnalog = new C3dRequiredAnalog();

            // Get ANALOG:BITS
            int? bits = c3dFile.Parameters.TryGetParameter("analog", "bits")?.Data?.GetValue(0) as int?;
            // Because ANALOG:BITS is not always defined. It needs to be "guesstimated".
            //https://tss-22.github.io/SHARP3D/c3d_docs/parameters/required/analog/analog-bits.html
            if (
                bits == null ||
                bits <= 0
            )
            {
                long maxValue = 0;
                for (int idChannel = 0; idChannel < c3dFile.Analogs.Count; idChannel++)
                {
                    for (int idFrame = 0; idFrame < c3dFile.Analogs[idChannel].Count; idChannel++)
                    {
                        foreach (float value in c3dFile.Analogs[idChannel][idFrame])
                        {
                            if(Math.Abs(value) > maxValue)
                            {
                                maxValue = (long)Math.Abs(value);
                            }
                        }
                    }
                }
                bits = GuessAnalogBit(
                    c3dFile.Info.DataTypeFile,
                    c3dFile.Info.AnalogFormat,
                    maxValue
                    );
            }

            fileAnalog.Bits = (int)bits;
            fileAnalog.GeneralScale = c3dFile.Parameters.TryGetParameter("analog", "bits")?.Data?.GetValue(0) as float? ?? 1;
            fileAnalog.Rate = c3dFile.Parameters.TryGetParameter("analog", "rate")?.Data?.GetValue(0) as float? ?? 0.0f;
            fileAnalog.Used = c3dFile.Analogs.Count;
            fileAnalog.ChannelScale = GetCorrectAnalogScales(c3dFile);
            fileAnalog.Offset = GetAnalogOffset(c3dFile);
            fileAnalog.Labels = GetXParameters(c3dFile, fileAnalog.Used, "analog", "labels");
            fileAnalog.Descriptions = GetXParameters(c3dFile, fileAnalog.Used, "analog", "descriptions");
            fileAnalog.Units = GetXParameters(c3dFile, fileAnalog.Used, "analog", "units");
            fileAnalog.AnalogframePerFrame = c3dFile.ComputeAnalogFramesPerFrame(
                    c3dFile.Parameters.TryGetParameter("point", "rate")?.Data?.GetValue(0) as float? ?? 1.0f,
                    c3dFile.Parameters.TryGetParameter("analog", "rate")?.Data?.GetValue(0) as float? ?? 0.0f
                    );
            return fileAnalog;
        }

        internal static C3dRequiredPoint GetRequiredParameterPoint(C3dFile c3dFile)
        {
            // No need for Scale factor has it is unecessary for C3d and will be recomputed when saving
            C3dRequiredPoint filePoint = new C3dRequiredPoint();

            filePoint.Rate = c3dFile.Parameters.TryGetParameter("point", "rate")?.Data?.GetValue(0) as float? ?? 0f;
            filePoint.Used = c3dFile.Points.Count;
            filePoint.Labels = GetXParameters(c3dFile, filePoint.Used, "point", "labels");
            filePoint.Descriptions = GetXParameters(c3dFile, filePoint.Used, "point", "descriptions");
            filePoint.Frames = c3dFile.Points.Count > 0 ? c3dFile.Points[0].Count : c3dFile.GetNumberOfFrame();

            char[]? tempUnits = c3dFile.Parameters.TryGetParameter("point", "units")?.Data as char[];
            if (tempUnits == null)
            {
                filePoint.Units = "mm";
                Console.Error.Write("WARNING: POINT:UNITS is not populated. Defaulting to default C3D Point units: 'mm'");
            }
            else
            {
                filePoint.Units = new string(tempUnits).Trim().TrimEnd('\0');
            }
            
            return filePoint;
        }
    }
}
