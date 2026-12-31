using SHARP3D.Utils.Enum;
using System.Numerics;

namespace SHARP3D.IO.Parameter.Required
{
    public class C3dRequiredForceplate
    {
        public float[][,] CalibrationMatrix = new float[][,] { }; 
        public List<int[]> Channel = new List<int[]> { }; // We keep the typo to be consistant with the C3D Doc. It won't be used by the user anyway.
        public List<Vector3[]> Corners = new List<Vector3[]>();
        public string[][] Labels = new string[][] { };
        public string[][] Descriptions = new string[][] { };
        public List<Vector3> Origin = new List<Vector3>();
        public ForceplateType[] Type = new ForceplateType[] { };
        public int Used = 0;
        public (int, int) Zero = (0, 0);

        public bool IsChannelCountValid(int idPlate) 
        {
            return Channel[idPlate].Length >= MinChannelsFor(Type[idPlate]);
        }

        static int MinChannelsFor(ForceplateType type) => type switch
        {
            ForceplateType.TYPE_3 => 8,
            ForceplateType.TYPE_1 or ForceplateType.TYPE_2 or ForceplateType.TYPE_4 => 6,
            _ => 0
        };
    }
}
