namespace SHARP3D.Utils.Structure
{
    public struct CameraMaskVector
    {
        private readonly bool[] _cameras = new bool[7];

        public bool this[int index]
        {
            get => _cameras[index];
            set => _cameras[index] = value;
        }

        public bool Camera1 { get => _cameras[0]; set => _cameras[0] = value; }
        public bool Camera2 { get => _cameras[1]; set => _cameras[1] = value; }
        public bool Camera3 { get => _cameras[2]; set => _cameras[2] = value; }
        public bool Camera4 { get => _cameras[3]; set => _cameras[3] = value; }
        public bool Camera5 { get => _cameras[4]; set => _cameras[4] = value; }
        public bool Camera6 { get => _cameras[5]; set => _cameras[5] = value; }
        public bool Camera7 { get => _cameras[6]; set => _cameras[6] = value; }

        public CameraMaskVector(bool camera1, bool camera2, bool camera3, bool camera4, bool camera5, bool camera6, bool camera7)
        {
            Camera1 = camera1;
            Camera2 = camera2;
            Camera3 = camera3;
            Camera4 = camera4;
            Camera5 = camera5;
            Camera6 = camera6;
            Camera7 = camera7;
        }

        public CameraMaskVector()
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
