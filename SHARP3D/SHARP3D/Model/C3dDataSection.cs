using SHARP3D.Model.Data;

namespace SHARP3D.Model
{
    public class C3dDataSection
    {
        public List<C3dTrajectory> Points = new List<C3dTrajectory>();
        public List<C3dAnalogChannel> Analogs = new List<C3dAnalogChannel>();
        public List<C3dForceplate> Forceplates = new List<C3dForceplate>();
    }
}
