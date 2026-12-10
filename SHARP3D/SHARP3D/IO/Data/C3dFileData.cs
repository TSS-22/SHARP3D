using SHARP3D.Utils.Structure;

namespace SHARP3D.IO.Data
{
    public struct C3dFileData
    {
        /// <summary>
        /// Gets or sets a list of 3D point arrays, where each array represents a frame of 3D points.
        /// </summary>
        public List<List<C3dFilePoint>> Points;

        /// <summary>
        /// Gets or sets a list of 2D float arrays, where each array represents a frame of analog data.
        /// </summary>
        public List<List<float[]>> Analogs;
    }
}
