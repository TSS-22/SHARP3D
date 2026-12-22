using SHARP3D.Model.Data;


namespace SHARP3D.Serialization
{
    public static class C3dHeaderEncoder
    {
        // This function add the +1 block from the parameter length to compute blocks to data start.
        public static byte[] HeaderToBinaries(int blockLengthParameterSection)
        {
            List<byte> header = new List<byte>();
            //   Byte 1: uint8, Byte 2: char Byte 1: Number of 512 - byte blocks to Parameter Section +1.
            header.Add(0x02);
            //    Byte 2: Data storage format flag.
            header.Add(0x50);
            //2   uint16 Number of markers stored in each Data Frame.
            header.AddRange(BitConverter.GetBytes((ushort)Data.Points.Length));
            //3   uint16 Total number of analog samples per Data Frame.
            int totalNumberAnalogChannels = Data.Analogs.Length;
            foreach (C3dForceplate forceplate in Data.Forceplates)
            {
                totalNumberAnalogChannels = totalNumberAnalogChannels + forceplate.Channels.Length;
            }
            header.AddRange(BitConverter.GetBytes((ushort)(Required.Analog.AnalogframePerFrame * totalNumberAnalogChannels)));
            //4   uint16 First frame number of raw data(not used / misleading).
            header.AddRange(BitConverter.GetBytes((ushort)1));
            //5   uint16 Last frame number of raw data(not used / misleading).
            header.AddRange(BitConverter.GetBytes((ushort)Required.Point.Frames));
            //6   uint16 Maximum 3D frame interpolation gap.
            header.AddRange(BitConverter.GetBytes((ushort)Required.Point.MaximumInterpolationGap));
            //7 - 8     float32 Data Scale factor.
            float maximumValue = 0f;
            (float?[,,] allPointsData, _, _) = Data.GetAllPointsData();
            foreach (float? point in allPointsData)
            {
                if (point.HasValue && Math.Abs(point.Value) > maximumValue)
                {
                    maximumValue = Math.Abs(point.Value);
                }
            }
            header.AddRange(BitConverter.GetBytes(maximumValue != 0 ? -(maximumValue / 32000f) : -1));
            //9   uint16 Number of 512 - byte blocks to the Data Section + 1.
            header.AddRange(BitConverter.GetBytes((ushort)(blockLengthParameterSection + 2))); // Because C3D doesn't start at index 0
            //10  uint16 Analog Frames per Data Frame.
            header.AddRange(BitConverter.GetBytes((ushort)Required.Analog.AnalogframePerFrame));
            //11 - 12   float32     3D Point Data acquisition rate in Hertz.
            header.AddRange(BitConverter.GetBytes(Required.Point.Rate));
            //13 - 149  — 	Not used.
            for (int i = 0; i < 137; i++)
            {
                header.AddRange(BitConverter.GetBytes((ushort)0));
            }
            //150     uint16 Indicates support for 2 or 4 - character Header Event labels.
            header.AddRange(BitConverter.GetBytes((ushort)12345));
            //151     uint16  Number of Header Events(0 - 18).
            header.AddRange(BitConverter.GetBytes((ushort)HeaderEvents.Length));
            //152 	— 	Not used.
            header.AddRange(BitConverter.GetBytes((ushort)0));
            //153 - 188     float32     Header Event times in seconds.
            for (int i = 0; i < 18; i++)
            {
                if (i < HeaderEvents.Length)
                {
                    header.AddRange(BitConverter.GetBytes(HeaderEvents[i].EventTime));
                }
                else
                {
                    header.AddRange(BitConverter.GetBytes(0f));
                }
            }
            //189 - 197     uint8   Header Event flag(0x00 = ON, 0x01 = OFF).
            for (int i = 0; i < 18; i++)
            {
                if (i < HeaderEvents.Length)
                {
                    header.Add((byte)HeaderEvents[i].DisplayFlag);
                }
                else
                {
                    header.Add(0x00);
                }
            }
            //198 	— 	Not used.
            header.AddRange(BitConverter.GetBytes((ushort)0));
            //199 - 234     ASCII   Header Event labels(2 or 4 characters, depending on Word 150).
            for (int i = 0; i < 18; i++)
            {
                // If the header event support 4 character but the label is less
                // We add two null character
                if (i < HeaderEvents.Length)
                {
                    string label = HeaderEvents[i].EventLabel;
                    if (label.Length > 4)
                    {
                        label = label.Substring(0, 4);
                    }
                    else if (label.Length < 4)
                    {
                        label = label.PadRight(4, '\0');
                    }
                    header.AddRange(System.Text.Encoding.ASCII.GetBytes(label));
                }
                // For the unused event we fill them with null character
                else
                {
                    header.AddRange(System.Text.Encoding.ASCII.GetBytes("\0\0\0\0"));
                }
            }
            //235 - 256 	— 	Not used.
            for (int i = 0; i < 22; i++)
            {
                header.AddRange(BitConverter.GetBytes((ushort)0));
            }
            return header.ToArray();
        }
    }
}
