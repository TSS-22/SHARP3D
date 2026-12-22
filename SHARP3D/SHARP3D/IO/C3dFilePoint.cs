using SHARP3D.Utils.Structure;
using System.Numerics;

namespace SHARP3D.IO
{
    public class C3dFilePoint
    {
        public Vector3 Coordinate;

        public float AverageResidual;

        public CameraMaskVector CameraMask;

        public bool Raw;

        public bool Valid;
    }
}
