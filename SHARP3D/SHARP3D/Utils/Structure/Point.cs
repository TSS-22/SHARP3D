using System.Numerics;

namespace SHARP3D.Utils.Structure
{
    public struct Point
    {
        public Vector3 Coordinate;
        public float? Residual; // Non raw -> null values

        public C3dCameraMaskVector CameraMask;
    }
}
