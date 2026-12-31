namespace SHARP3D.Serialization
{
    public static class C3dEncoder
    {
        public static void WriteToBinary(
            C3d c3dObject,
            FileStream fs
            )
        {
            byte[] parameters = C3dParameterEncoder.ParametersToBinaries(c3dObject);
            // It should work all the time because the parameter length is padded with zero
            // So no need for ceiling and float cast, as the division will be round.
            byte[] header = C3dHeaderEncoder.HeaderToBinaries(c3dObject, parameters.Length / 512); // We add the +1 in the HeaderToBinaries function

            fs.Write(header);
            fs.Write(parameters);

            C3dDataEncoder.DataToBinaries(
                c3dObject,
                fs
                );
        }
    }
}
