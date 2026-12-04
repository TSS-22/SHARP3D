using SHARP3D.Utils.Structure;

namespace SHARP3D.Model.Data
{
    /// <summary>
    /// Represents a single 3D trajectory from a C3D motion-capture file:
    /// the frame-by-frame position record of one labeled marker
    /// (the C3D "POINT" data section).
    /// </summary>
    /// <remarks>
    /// <para>
    /// In a C3D file, every 3D point recorded by the acquisition system is
    /// stored as one sample per frame. A <see cref="C3dTrajectory"/> holds
    /// the full time series for one marker, in the coordinate unit declared
    /// by the file's <c>POINT:UNITS</c> parameter (commonly millimetres)..
    /// </para>
    /// <para>
    /// Markers are frequently occluded or unobservable for part of a trial.
    /// Rather than dropping the sample, C3D stores an invalid measurement
    /// flag; in this model that situation is represented by a
    /// <see langword="null"/> entry in <see cref="Data"/>, so the list length
    /// always matches the frame count. An <em>empty</em> list instead means
    /// the file contains no point data at all.
    /// </para>
    /// <para>
    /// Each sample carries, alongside its XYZ coordinates, the residual of
    /// the 3D reconstruction (its expected measurement error) and the
    /// per-camera visibility flags recorded by the capture hardware. Both
    /// are preserved when reading and are only carried over unchanged when
    /// converting units, except for the residual value itself which shares
    /// the coordinate unit.
    /// </para>
    /// </remarks>
    public class C3dTrajectory
    {
        /// <summary>
        /// Represents a single 3D trajectory from a C3D motion-capture file:
        /// the frame-by-frame position record of one labeled marker
        /// (the C3D "POINT" data section).
        /// </summary>
        /// <remarks>
        /// <para>
        /// In a C3D file, every 3D point recorded by the acquisition system is
        /// stored as one sample per frame. A <see cref="C3dTrajectory"/> holds
        /// the full time series for one marker, in the coordinate unit declared
        /// by the file's <c>POINT:UNITS</c> parameter (commonly millimetres).
        /// The general layout of the C3D format — header, parameter groups and
        /// data sections — is described in the
        /// <see href="https://tss-22.github.io/SHARP3D/c3d_docs/c3d-general.html">SHARP3D C3D documentation</see>,
        /// an accessible re-edition of the official
        /// <see href="https://www.c3d.org/docs/C3D_User_Guide.pdf">C3D User Guide</see>.
        /// </para>
        /// <para>
        /// Markers are frequently occluded or unobservable for part of a trial.
        /// Rather than dropping the sample, C3D stores an invalid measurement
        /// flag; in this model that situation is represented by a
        /// <see langword="null"/> entry in <see cref="Data"/>, so the list length
        /// always matches the frame count. An <em>empty</em> list instead means
        /// the file contains no point data at all.
        /// </para>
        /// <para>
        /// Each sample carries, alongside its XYZ coordinates, the residual of
        /// the 3D reconstruction (its expected measurement error) and the
        /// per-camera visibility flags recorded by the capture hardware. Both
        /// are preserved when reading and are only carried over unchanged when
        /// converting units, except for the residual value itself which shares
        /// the coordinate unit.
        /// </para>
        /// </remarks>
        /// <seealso href="https://tss-22.github.io/SHARP3D/c3d_docs/c3d-general.html">
        /// SHARP3D documentation — General informations about the C3D format
        /// </seealso>
        public class C3dTrajectory
        {
            /// <summary>
            /// The <c>POINT:LABELS</c> entry of this trajectory: the marker
            /// name as declared in the file (e.g. "LASI", "RHEE").
            /// Falls back to a placeholder value when the file provides no label.
            /// </summary>
            public string Label = "Unkown";

            /// <summary>
            /// The <c>POINT:DESCRIPTIONS</c> entry of this trajectory, or a
            /// placeholder text when the file provides none.
            /// </summary>
            public string Description = "No description provided for trajectory.";

            /// <summary>
            /// The physical unit of the XYZ coordinates, from the
            /// <c>POINT:UNITS</c> parameter. C3D files conventionally use
            /// millimetres, hence the default value.
            /// </summary>
            public string Units = "mm";

            /// <summary>
            /// The per-frame samples of this trajectory.
            /// </summary>
            /// <remarks>
            /// Index <c>i</c> corresponds to frame <c>i</c> of the capture:
            /// <list type="bullet">
            /// <item>A <see langword="null"/> entry marks an invalid sample
            /// (marker occluded / measurement not valid for that frame).</item>
            /// <item>An empty list means the file contains no point data
            /// whatsoever, as opposed to a trajectory whose samples are all
            /// invalid.</item>
            /// </list>
            /// </remarks>
            public List<Point?> Data = new List<Point?>(); // Non valid -> null values No point data -> empty

            /// <summary>
            /// Converts the XYZ coordinates and residuals of every valid sample
            /// to a new unit by multiplying them by
            /// <paramref name="factor"/>, and updates <see cref="Units"/>.
            /// Invalid (<see langword="null"/>) samples are left untouched.
            /// </summary>
            /// <remarks>
            /// <para>
            /// For a valid conversion from unit <c>u</c> to unit <c>u'</c>, the
            /// caller must supply the corresponding multiplicative factor
            /// (e.g. factor = 10.0 to convert millimetres to centimetres).
            /// </para>
            /// <para>
            /// The per-sample camera visibility flags are copied unchanged:
            /// they describe which capture cameras saw the marker, a piece of
            /// information that has no dependence on the coordinate unit.
            /// The residual is converted like the coordinates because it is
            /// expressed in the same physical unit.
            /// </para>
            /// </remarks>
            /// <param name="newUnit">The new unit label to store in <see cref="Units"/> (e.g. "cm", "m").</param>
            /// <param name="factor">Multiplier converting the current unit to <paramref name="newUnit"/>.</param>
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
