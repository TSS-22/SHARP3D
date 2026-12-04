using SHARP3D.Utils.Structure;

namespace SHARP3D.Model.Data
{
    public class C3dTrajectory
    {
        public string Label = "Unkown";
        public string Description = "No description provided for trajectory.";
        public string Units = "mm";

        public List<Point?> Data = new List<Point?>(); // Non valid -> null values No point data -> empty

        public void ChangePointUnit(string newUnit, float factor)
        {
            for (int i = 0; i < Data.Count; i++)
            {
                if(Data != null)
                {
                    Data[i] = new Point
                    {
                        X = Data[i].Value.X * factor,
                        Y = Data[i].Value.Y * factor,
                        Z = Data[i].Value.Z * factor,
                        Residual = Data[i].Value.Residual.HasValue ? Data[i].Value.Residual.Value * factor : null,
                        Camera1 = Data[i].Value.Camera1,
                        Camera2 = Data[i].Value.Camera2,
                        Camera3 = Data[i].Value.Camera3,
                        Camera4 = Data[i].Value.Camera4,
                        Camera5 = Data[i].Value.Camera5,
                        Camera6 = Data[i].Value.Camera6,
                        Camera7 = Data[i].Value.Camera7
                    };
                }                
            }
        }

    }
}
