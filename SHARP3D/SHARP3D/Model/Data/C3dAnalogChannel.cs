namespace SHARP3D.Model.Data
{
    public class C3dAnalogChannel
    {
        public int Bits = 12; // In case we have differents bits resolution. Wont be useful for C3D but will be for our file type.

        public string Label = "Unkown";
        public string Description = "No description provided";
        public string Units { get; private set; }
        

        public float Rate = 0.0f; // At the moment it might be useless as the rate is infered from the data length in comparison with the Point.Data length

        public float GeneralScale = 1.0f;
        public float Scale { get; private set; }
        public int Offset { get; private set; }

        public List<float> Data = new List<float>();
        public bool Scaled = false;

        public C3dAnalogChannel(
            int bits,
            string label,
            string description,
            string units,
            float rate,
            float generalScale,
            float scale,
            int offset,
            List<float> unscaledData
            )
        {
            Bits = bits;

            Label = label;
            Description = description;
            Units = units;

            Rate = rate;
            GeneralScale = generalScale;
            Scale = scale;
            
            Offset = offset;
            
            Data = unscaledData;
            Scaled = false;
        }

        
        private float DescaleDataPoint(float scaledValue)
        {
            // There are case where ANALOG:SCALE is set to 0.0
            // I suppose it is in order to "cancel" this channel.
            // Not the cleanest solution, but at least easily found and corrected
            if (GeneralScale == 0 || Scale == 0)
            {
                return 0.0f;
            }
            else
            {
                return scaledValue / (GeneralScale * Scale) + Offset;
            }
                
        }

        public void DescaleData()
        {
            if (Scaled)
            {
                for (int i = 0; i < Data.Count; i++)
                {
                    Data[i] = DescaleDataPoint(Data[i]);
                }
                Scaled = false;
            }
        }

        private float ScaleDataPoint(float rawValue) 
        {
            return (rawValue - Offset) * Scale * GeneralScale;
        }

        public void ScaleData()
        {
            if (!Scaled)
            {
                for (int i = 0; i < Data.Count; i++)
                {
                    Data[i] = ScaleDataPoint(Data[i]);
                }
                Scaled = true;
            }
        }

        public void SetUnit(string newUnits, float conversionFactor)
        {
            Units = newUnits;
            if (!Scaled)
            {
                ScaleData();
            }
            for (int i = 0; i < Data.Count; i++)
            {
                Data[i] = Data[i] * conversionFactor;
            }
        }

        public void SetOffset(int newOffset)
        {
            DescaleData();
            Offset = newOffset;
            ScaleData();
        }

        public void SetScale(float newScale)
        {
            DescaleData();
            Scale = newScale;
            ScaleData();
        }

    }
}
