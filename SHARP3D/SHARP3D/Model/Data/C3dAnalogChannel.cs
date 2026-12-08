namespace SHARP3D.Model.Data
{
    /// <summary>
    /// Represents a single analog channel from a C3D motion-capture file
    /// (the ANALOG section: force plates, EMG, accelerometers, etc.).
    /// </summary>
    /// <remarks>
    /// <para>
    /// In the C3D format, analog samples are stored as raw integer values.
    /// The physical value of a sample is recovered as:
    /// <c>physical = (raw - Offset) * Scale * GeneralScale</c>,
    /// where <see cref="Scale"/> is the per-channel ANALOG:SCALE factor,
    /// <see cref="GeneralScale"/> is the group-level ANALOG:GENERAL:SCALE
    /// factor (usually 1.0), and <see cref="Offset"/> is the per-channel
    /// ANALOG:OFFSET baseline.
    /// </para>
    /// </remarks>
    public class C3dAnalogChannel
    {
        /// <summary>
        /// ADC resolution in bits (typically 12 for standard C3D files).
        /// Not required by the C3D format itself, but kept for future
        /// file types with a different sampling resolution.
        /// </summary>
        public int Bits = 12; // In case we have differents bits resolution. Wont be useful for C3D but will be for our file type.

        /// <summary>
        /// The ANALOG:LABEL of the channel (e.g. "Fz1" for the vertical
        /// force of force plate 1). Defaults to a placeholder value when
        /// the source file provides no label.
        /// </summary>
        public string Label = "Unkown";

        /// <summary>
        /// The ANALOG:DESCRIPTION of the channel, or a placeholder text
        /// when the source file provides none.
        /// </summary>
        public string Description = "No description provided";

        /// <summary>
        /// The physical unit of the channel data (e.g. "N" for force,
        /// "V" for voltage), as declared by ANALOG:UNITS.
        /// </summary>
        public string Units { get; set; }


        /// <summary>
        /// Sampling rate of the channel in Hz. Currently unused: the effective rate is inferred from the ratio between the
        /// analog data length and <c>Point.Data</c> length (ANALOG:RATE vs
        /// POINT:RATE).
        /// </summary>
        public float Rate = 0.0f; // At the moment it might be useless as the rate is infered from the data length in comparison with the Point.Data length

        /// <summary>
        /// The ANALOG:GENERAL:SCALE factor shared by all channels of the
        /// file. Usually 1.0; it is applied multiplicatively together
        /// with the per-channel <see cref="Scale"/>.
        /// </summary>
        public float GeneralScale = 1.0f;

        /// <summary>
        /// The per-channel ANALOG:SCALE factor multiplying the de-offset
        /// raw sample to yield a physical value.
        /// </summary>
        public float Scale { get; set; }

        /// <summary>
        /// The per-channel ANALOG:OFFSET baseline value subtracted from
        /// the raw sample before scaling.
        /// </summary>
        public int Offset { get; set; }

        /// <summary>
        /// The sample series of this channel. Contains raw integer-scale
        /// samples.
        /// </summary>
        public List<float> Data = new List<float>();


        /// <summary>
        /// Initializes a new analog channel from the values read in the
        /// C3D ANALOG section. The channel starts in the scaled state:
        /// <paramref name="unscaledData"/> is expected to hold raw samples.
        /// </summary>
        /// <param name="bits">ADC resolution in bits (see <see cref="Bits"/>).</param>
        /// <param name="label">Channel label from ANALOG:LABEL (see <see cref="Label"/>).</param>
        /// <param name="description">Channel description from ANALOG:DESCRIPTION (see <see cref="Description"/>).</param>
        /// <param name="units">Physical unit from ANALOG:UNITS (see <see cref="Units"/>).</param>
        /// <param name="rate">Sampling rate in Hz (see <see cref="Rate"/>).</param>
        /// <param name="generalScale">Group-level GENERAL:SCALE factor (see <see cref="GeneralScale"/>).</param>
        /// <param name="scale">Per-channel SCALE factor (see <see cref="Scale"/>).</param>
        /// <param name="offset">Per-channel OFFSET baseline (see <see cref="Offset"/>).</param>
        /// <param name="unscaledData">Raw sample series, used to initialize <see cref="Data"/>.</param>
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
        }


        /// <summary>
        /// Converts a single raw sample to a physical value using the C3D
        /// scaling equation: <c>(raw - Offset) * Scale * GeneralScale</c>.
        /// </summary>
        /// <param name="rawValue">A raw (unscaled) sample value.</param>
        /// <returns>The corresponding physical (scaled) sample value.</returns>
        public float GetScaledDataPoint(float rawValue) 
        {
            return (rawValue - Offset) * Scale * GeneralScale;
        }


        /// <summary>
        /// Return all samples in <see cref="Data"/> from raw samples to
        /// physical (scaled) values.
        /// </summary>
        public List<float> GetScaledData()
        {
            List<float> scaledData = new List<float>();
            for (int i = 0; i < Data.Count; i++)
            {
                scaledData.Add(GetScaledDataPoint(Data[i]));
            }

            return scaledData;
        }
    }
}
