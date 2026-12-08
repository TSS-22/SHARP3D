namespace SHARP3D.Utils.Structure
{
    public struct C3dCameraMaskVector
    {
        public bool Camera1;
        public bool Camera2;
        public bool Camera3;
        public bool Camera4;
        public bool Camera5;
        public bool Camera6;
        public bool Camera7;

        public C3dCameraMaskVector(bool camera1, bool camera2, bool camera3, bool camera4, bool camera5, bool camera6, bool camera7)
        {
            Camera1 = camera1;
            Camera2 = camera2;
            Camera3 = camera3;
            Camera4 = camera4;
            Camera5 = camera5;
            Camera6 = camera6;
            Camera7 = camera7;
        }

        public C3dCameraMaskVector()
        {
            Camera1 = false;
            Camera2 = false;
            Camera3 = false;
            Camera4 = false;
            Camera5 = false;
            Camera6 = false;
            Camera7 = false;
        }
    }
}
