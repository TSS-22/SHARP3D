using System.Numerics;

namespace SHARP3D.Utils.Structure
{
    public struct ForceplateData
    {
        public List<Vector3> Force;

        public List<Vector3> Moment;

        public List<Vector2> CenterOfPressure;

        public ForceplateData()
        {
            Force = new List<Vector3>();
            Moment = new List<Vector3>();
            CenterOfPressure = new List<Vector2>();
        }

        public ForceplateData(List<Vector3> force, List<Vector3> moment, List<Vector2> centerOfPressure)
        {
            Force = force;
            Moment = moment;
            CenterOfPressure = centerOfPressure;
        }
    }
}
