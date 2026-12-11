using SHARP3D.Utils.Enum;
using System.Numerics;

namespace SHARP3D.IO.Parameter.Required
{
    public class C3dFileRequiredForceplate
    {
        public float[][,] CalibrationMatrix = new float[][,] { }; 
        public int[][] Channel = new int[][] { }; // We keep the typo to be consistant with the C3D Doc. It won't be used by the user anyway.
        public List<Vector3[]> Corners = new List<Vector3[]>();
        public string[][] Labels = new string[][] { };
        public string[][] Descriptions = new string[][] { };
        public List<Vector3> Origin = new List<Vector3>();
        public ForceplateType[] Type = new ForceplateType[] { };
        public int Used = 0;
        public (int, int) Zero = (0, 0);
    }
}
