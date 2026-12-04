using SHARP3D.IO.Header;
using SHARP3D.Model.Data;
using SHARP3D.Model.Parameter;
using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Logic;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace SHARP3D
{
    public class C3d
    {
        public string? FilePath = null;

        public float Rate = 0; // Mocap acquisition frequency
        public int Frames = 0;
        public int MaximumInterpolationGap = 0;
        public int AnalogFramePerFrame = 0;

        public C3dFileHeaderEvent[] HeaderEvents = new C3dFileHeaderEvent[] { };

        public C3dParameterSection Parameters = new C3dParameterSection();
        
        public List<C3dTrajectory> Points = new List<C3dTrajectory>();
        public List<C3dAnalogChannel> AnalogChannels = new List<C3dAnalogChannel>();
        public List<C3dForceplate> Forceplates = new List<C3dForceplate>();

        public C3d() { }

        public C3d(string filePath)
        {
            C3dFile c3dFile = C3dFile.LoadFromFile(filePath);
            FilePath = c3dFile.FilePath;

            HeaderEvents = c3dFile.Header.Events;

            Rate = c3dFile.Point.Rate;
            Frames = c3dFile.Point.Frames;
            MaximumInterpolationGap = c3dFile.Header.MaxFrameIntepolationGap;
            AnalogFramePerFrame = c3dFile.Analog.AnalogframePerFrame;


            Parameters = new C3dParameterSection(c3dFile.Parameters);

            Data = new C3dData(c3dFile);

            Parameters.DeleteUneededParametersFromFiles();
        }

        public void ChangeGeneralScale(float generalScale)
        {
            foreach (C3dAnalogChannel channel in Data.Analogs)
            {
                for (int i = 0; i < channel.Data.Length; i++)
                {
                    channel.Data[i] = channel.Data[i] / Required.Analog.GeneralScale * generalScale;
                }
            }

            for (int idPlate = 0; idPlate < Data.Forceplates.Length; idPlate++)
            {
                foreach (C3dAnalogChannel channel in Data.Forceplates[idPlate].Channels)
                {
                    for (int i = 0; i < channel.Data.Length; i++)
                    {
                        channel.Data[i] = channel.Data[i] / Required.Analog.GeneralScale * generalScale;
                    }
                }
            }

            Required.Analog.GeneralScale = generalScale;
        }

        // TODO
        public int AddFrame()
        {
            return Data.Points.Length != 0 ? Data.Points[0].Residual.Length : 0;
        }

        // TODO
        public int DeleteFrame(int idFrameToDelete)
        {
            foreach (C3dTrajectory trajectory in Data.Points)
            {

            }

            foreach (C3dAnalogChannel channel in Data.Analogs)
            {

            }

            foreach (C3dForceplate forcePlate in Data.Forceplates)
            {

            }

            return Data.Points.Length != 0 ? Data.Points[0].Residual.Length : 0;
        }

        public void Save(string filePath, string fileName, FileFrameFormat fileFrameFormat = FileFrameFormat.C3D_STANDARD)
        {
            var fs = new FileStream(
                $"{filePath}/{fileName}.c3d",
                FileMode.OpenOrCreate,     // Create if doesn't exist
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.Asynchronous   // Enable async
            );
            fs.Seek(0, SeekOrigin.Begin);

            try 
            {
                
            }
            finally
            {
                fs.Close();
            }
        }
    }
}
