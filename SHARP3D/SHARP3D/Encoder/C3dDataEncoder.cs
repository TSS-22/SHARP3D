using SHARP3D.Model.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SHARP3D.Serialization
{
    public static class C3dDataEncoder
    {
        public static void DataToBinaries(
           float scaleFactor,
           FileStream fs
           )
        {
            for (int idFrame = 0; idFrame < Required.Point.Frames; idFrame++)
            {
                foreach (C3dTrajectory trajectory in Data.Points)
                {
                    // X Y Z values
                    // X
                    float? tempCoordinate = trajectory.Point[idFrame, 0];
                    float x = tempCoordinate != null ? (float)tempCoordinate : 0;
                    // Y
                    tempCoordinate = trajectory.Point[idFrame, 1];
                    float y = tempCoordinate != null ? (float)tempCoordinate : 0;
                    // Z
                    tempCoordinate = trajectory.Point[idFrame, 2];
                    float z = tempCoordinate != null ? (float)tempCoordinate : 0;

                    fs.Write(BitConverter.GetBytes(x));
                    fs.Write(BitConverter.GetBytes(y));
                    fs.Write(BitConverter.GetBytes(z));

                    // BIT 1: Camera mask and IsValid
                    byte bit1 = 0b00000000;
                    if (
                        trajectory.Point[idFrame, 0] == null
                        || trajectory.Point[idFrame, 1] == null
                        || trajectory.Point[idFrame, 2] == null)
                    {
                        bit1 = 0b10000000;
                    }
                    for (int idCam = 0; idCam < 7; idCam++) // We stickt ot 7 camera only at the moment as per C3D convention
                    {
                        if (trajectory.CameraMask[idFrame, idCam] == true)
                        {
                            bit1 |= (byte)(1 << idCam);
                        }
                    }

                    // BIT 2: Residual. We need black magic here lol Or the residuals will be corrupted
                    // We limit the residual precision to limit the amount of corruption
                    byte bit2 = 0b00000000; // I was thinking it might need to be 0b11111111 
                    if (trajectory.Residual[idFrame] != null)
                    {
                        // We get the number of valid decimal via log10 and then ceil it.
                        //Math.Log10 tells you the order of magnitude.Math.Ceiling rounds up to the next "clean" power of 10, which becomes your effective step.Negating gives you the decimal count.
                        //Edge Cases to Watch
                        //Precision ≥ 1: Log10(1) = 0, so decimalPlaces = 0 — everything rounds to integers. That's probably correct (if your precision is "1 unit," you don't need decimals).
                        //Precision exactly a power of 10: Log10(0.01) = -2 exactly, Ceiling(-2) = -2, so decimalPlaces = 2.Clean.
                        //Negative precision: doesn't make physical sense here — guard against it if your data could produce one.
                        int decimalPlaces = Math.Max(0, -(int)Math.Ceiling(Math.Log10(scaleFactor)));
                        // Limit the precision
                        double result = Math.Round((double)trajectory.Residual[idFrame], decimalPlaces);
                        bit2 = (byte)Math.Ceiling(result / scaleFactor);
                    }

                    // Aggregate the bits in a Int16
                    // Low bit first
                    short int16ByteAggregate = BitConverter.ToInt16(new byte[] { bit2, bit1 });
                    float float32ByteAggregate = int16ByteAggregate;
                    // Write the byte 4
                    fs.Write(BitConverter.GetBytes(float32ByteAggregate));

                }
                for (int idAnalogFrame = 0; idAnalogFrame < Required.Analog.AnalogframePerFrame; idAnalogFrame++)
                {
                    foreach (C3dForceplate forceplate in Data.Forceplates)
                    {
                        for (int idChannel = 0; idChannel < forceplate.Channels.Length; idChannel++)
                        {
                            fs.Write(BitConverter.GetBytes(forceplate.Channels[idChannel].DescaleData(forceplate.Channels[idChannel].Data[idFrame * Required.Analog.AnalogframePerFrame + idAnalogFrame], Required.Analog.GeneralScale)));
                        }
                    }
                    for (int idChannel = 0; idChannel < Data.Analogs.Length; idChannel++)
                    {
                        fs.Write(BitConverter.GetBytes(Data.Analogs[idChannel].DescaleData(Data.Analogs[idChannel].Data[idFrame * Required.Analog.AnalogframePerFrame + idAnalogFrame], Required.Analog.GeneralScale)));
                    }
                }
            }
        }


    }
}
