using SHARP3D.Model.Data;


namespace SHARP3D.Serialization
{
    internal static class C3dHeaderEncoder
    {
        // This function add the +1 block from the parameter length to compute blocks to data start.
        public static byte[] HeaderToBinaries(C3d c3dObject, int blockLengthParameterSection)
        {
            List<byte> header = new List<byte>();
            //   Byte 1: uint8, Byte 2: char Byte 1: Number of 512 - byte blocks to Parameter Section +1.
            header.Add(0x02);
            //    Byte 2: Data storage format flag.
            header.Add(0x50);
            //2   uint16 Number of markers stored in each Data Frame.
            header.AddRange(BitConverter.GetBytes((ushort)c3dObject.Data.Points.Count));
            //3   uint16 Total number of analog samples per Data Frame.
            int totalNumberAnalogChannels = c3dObject.Data.Analogs.Count;
            foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
            {
                totalNumberAnalogChannels = totalNumberAnalogChannels + forceplate.Channels.Count;
            }
            header.AddRange(BitConverter.GetBytes((ushort)(c3dObject.AnalogFramePerFrame * totalNumberAnalogChannels)));
            //4   uint16 First frame number of raw data(not used / misleading).
            header.AddRange(BitConverter.GetBytes((ushort)1));
            //5   uint16 Last frame number of raw data(not used / misleading).
            header.AddRange(BitConverter.GetBytes((ushort)c3dObject.Frames));
            //6   uint16 Maximum 3D frame interpolation gap.
            header.AddRange(BitConverter.GetBytes((ushort)c3dObject.MaximumInterpolationGap));
            //7 - 8     float32 Data Scale factor.
            header.AddRange(BitConverter.GetBytes(c3dObject.GetScaleFactor()));
            //9   uint16 Number of 512 - byte blocks to the Data Section + 1.
            header.AddRange(BitConverter.GetBytes((ushort)(blockLengthParameterSection + 2))); // Because C3D doesn't start at index 0
            //10  uint16 Analog Frames per Data Frame.
            header.AddRange(BitConverter.GetBytes((ushort)c3dObject.AnalogFramePerFrame));
            //11 - 12   float32 3D Point Data acquisition rate in Hertz.
            header.AddRange(BitConverter.GetBytes(c3dObject.Rate));
            //13 - 149  — 	Not used.
            for (int i = 0; i < 137; i++)
            {
                header.AddRange(BitConverter.GetBytes((ushort)0));
            }
            //150     uint16 Indicates support for 2 or 4 - character Header Event labels.
            header.AddRange(BitConverter.GetBytes((ushort)12345));
            //151     uint16  Number of Header Events(0 - 18).
            header.AddRange(BitConverter.GetBytes((ushort)c3dObject.Events.HeaderEvents.Count));
            //152 	— 	Not used.
            header.AddRange(BitConverter.GetBytes((ushort)0));
            //153 - 188     float32     Header Event times in seconds.
            for (int i = 0; i < 18; i++)
            {
                if (i < c3dObject.Events.HeaderEvents.Count)
                {
                    header.AddRange(BitConverter.GetBytes(c3dObject.Events.HeaderEvents[i].EventTime));
                }
                else
                {
                    header.AddRange(BitConverter.GetBytes(0f));
                }
            }
            //189 - 197     uint8   Header Event flag(0x00 = ON, 0x01 = OFF).
            for (int i = 0; i < 18; i++)
            {
                if (i < c3dObject.Events.HeaderEvents.Count)
                {
                    header.Add((byte)c3dObject.Events.HeaderEvents[i].DisplayFlag);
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
                if (i < c3dObject.Events.HeaderEvents.Count)
                {
                    string label = c3dObject.Events.HeaderEvents[i].EventLabel;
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
