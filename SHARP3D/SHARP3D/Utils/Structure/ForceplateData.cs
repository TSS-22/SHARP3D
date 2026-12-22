using System.Numerics;

namespace SHARP3D.Utils.Structure
{
    public struct ForceplateData
    {
        public List<Vector3> Force;

        public List<Vector3> Moment;

        public List<Vector3> CenterOfPressure;

        public List<Vector3> FreeMomentZ;

        public ForceplateData()
        {
            Force = new List<Vector3>();
            Moment = new List<Vector3>();
            CenterOfPressure = new List<Vector3>();
            FreeMomentZ = new List<Vector3>();
        }

        public ForceplateData(List<Vector3> force, List<Vector3> moment, List<Vector3> centerOfPressure, List<Vector3> freeMomentZ)
        {
            Force = force;
            Moment = moment;
            CenterOfPressure = centerOfPressure;
            FreeMomentZ = freeMomentZ;
        }
    }
}
