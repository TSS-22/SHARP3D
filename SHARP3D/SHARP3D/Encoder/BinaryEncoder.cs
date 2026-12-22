namespace SHARP3D.Serialization
{
    public static class BinaryEncoder
    {
        public static byte[] WriteToBinary()
        {
            byte[] parameters = ParametersToBinaries();
            // It should work all the time because the parameter length is padded with zero
            // So no need for ceiling and float cast, as the division will be round.
            byte[] header = HeaderToBinaries(parameters.Length / 512); // We add the +1 in the HeaderToBinaries function

            fs.Write(header);
            fs.Write(parameters);

            // Compute scale factor.
            // This is another reason to put the computation of this managed parameter and their byte function into their respective class
            // To keep a single source of truth.
            float maximumPointValue = 0;
            foreach (C3dTrajectory trajectory in Data.Points)
            {
                foreach (float? val in trajectory.Point)
                {
                    if (val == null)
                    {
                        continue;
                    }
                    else if (Math.Abs((float)val) > maximumPointValue)
                    {
                        maximumPointValue = (float)val;
                    }
                }
            }
            DataToBinaries(
                maximumPointValue / 32000,
                fs
                );
        }
    }
}
