using System.Numerics;

namespace SHARP3D.Utils.Structure
{
    public struct C3dFilePoint
    {
        public Vector3 Coordinate;

        public float AverageResidual;

        public CameraMaskVector CameraMask;

        public bool Raw;

        public bool Valid;
    }
}
