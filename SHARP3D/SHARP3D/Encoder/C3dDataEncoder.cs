using SHARP3D.Model.Data;
using SHARP3D.Utils.Structure;


namespace SHARP3D.Serialization
{
    public static class C3dDataEncoder
    {
        public static void DataToBinaries(
            C3d c3dObject,
           float scaleFactor,
           FileStream fs
           )
        {
            for (int idFrame = 0; idFrame < c3dObject.Frames; idFrame++)
            {
                foreach (C3dTrajectory trajectory in c3dObject.Data.Points)
                {
                    if (trajectory.Data[idFrame].HasValue)
                    {
                        // Nullabillity is check above
                        // X
                        fs.Write(BitConverter.GetBytes(trajectory.Data[idFrame]!.Value.Coordinate.X));
                        // Y
                        fs.Write(BitConverter.GetBytes(trajectory.Data[idFrame]!.Value.Coordinate.Y));
                        // Z
                        fs.Write(BitConverter.GetBytes(trajectory.Data[idFrame]!.Value.Coordinate.Z));
                    }
                    else
                    {
                        // X
                        fs.Write(BitConverter.GetBytes(0.0f));
                        // Y
                        fs.Write(BitConverter.GetBytes(0.0f));
                        // Z
                        fs.Write(BitConverter.GetBytes(0.0f));
                    }

                    // Write the bytes
                    fs.Write(ComputeCameramaskAndResidualBytes(trajectory.Data[idFrame], scaleFactor));

                }
                for (int idAnalogFrame = 0; idAnalogFrame < c3dObject.AnalogFramePerFrame; idAnalogFrame++)
                {
                    foreach (C3dForceplate forceplate in c3dObject.Data.Forceplates)
                    {
                        for (int idChannel = 0; idChannel < forceplate.Channels.Count; idChannel++)
                        {
                            fs.Write(BitConverter.GetBytes(forceplate.Channels[idChannel].Data[idFrame * c3dObject.AnalogFramePerFrame + idAnalogFrame]));
                        }
                    }
                    for (int idChannel = 0; idChannel < c3dObject.Data.Analogs.Count; idChannel++)
                    {
                        fs.Write(BitConverter.GetBytes(c3dObject.Data.Analogs[idChannel].Data[idFrame * c3dObject.AnalogFramePerFrame + idAnalogFrame]));
                    }
                }
            }
        }

        private static byte[] ComputeCameramaskAndResidualBytes(C3dPoint? c3dPoint, float scaleFactor)
        {
            byte byte1 = 0b10000000;
            byte byte2 = 0b00000000; // TODO: I was thinking it might need to be 0b11111111 
            if (c3dPoint.HasValue)
            {
                byte1 = ComputeCameraMaskByte(c3dPoint.Value.CameraMask);
                if (c3dPoint.Value.Residual.HasValue)
                {
                    byte2 = ComputeResidualByte((float)c3dPoint.Value.Residual, scaleFactor);
                }
            }

            // Aggregate the bits in a Int16
            // Low bit first
            short int16ByteAggregate = BitConverter.ToInt16(new byte[] { byte2, byte1 });
            float float32ByteAggregate = int16ByteAggregate;
            return BitConverter.GetBytes(float32ByteAggregate);
        }

        private static byte ComputeCameraMaskByte(CameraMaskVector cameraMask)
        {
            // BYTE 1: Camera mask and IsValid
            byte byte1 = 0b00000000;
            for (int idCam = 0; idCam < 7; idCam++) // We stickt ot 7 camera only at the moment as per C3D convention
            {
                if (cameraMask[idCam] == true)
                {
                    byte1 |= (byte)(1 << idCam);
                }
            }
            return byte1;
        }

        private static byte ComputeResidualByte(float residual, float scaleFactor)
        {
            // BYTE 2: Residual.
            // We limit the residual precision to limit the amount of corruption
            
            // We get the number of valid decimal via log10 and then ceil it.
            //Math.Log10 tells you the order of magnitude.Math.Ceiling rounds up to the next "clean" power of 10, which becomes your effective step.Negating gives you the decimal count.
            //Edge Cases to Watch
            //Precision ≥ 1: Log10(1) = 0, so decimalPlaces = 0 — everything rounds to integers. That's probably correct (if your precision is "1 unit," you don't need decimals).
            //Precision exactly a power of 10: Log10(0.01) = -2 exactly, Ceiling(-2) = -2, so decimalPlaces = 2.Clean.
            //Negative precision: doesn't make physical sense here — guard against it if your data could produce one.
            int decimalPlaces = Math.Max(0, -(int)Math.Ceiling(Math.Log10(scaleFactor)));
            // Limit the precision
            double result = Math.Round((double)residual, decimalPlaces);
            return (byte)Math.Ceiling(result / scaleFactor);
        }

    }
}
