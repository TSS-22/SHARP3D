using System.Numerics;

namespace SHARP3D.Utils.Structure
{
    public struct C3dPoint
    {
        public Vector3 Coordinate;
        public float? Residual; // Non raw -> null values

        public CameraMaskVector CameraMask;
    }
}
