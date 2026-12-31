using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Structure;
using System.Numerics;

namespace SHARP3D.Model.Data
{
    /// <summary>
    /// Represents one force platform of a C3D motion-capture file
    /// (the <c>FORCE_PLATFORM</c> parameter group and its associated
    /// analog channels), and provides computations of ground reaction
    /// forces, moments, centers of pressure and free moments from the
    /// raw channel data.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A C3D file describes each force platform through several parameters:
    /// the plate <c>TYPE</c> (1 to 4, defining how many analog channels it
    /// uses and which quantities can be derived), the <c>CAL_MATRIX</c>
    /// used to convert voltages into forces and moments, the physical
    /// <c>CORNERS</c> and <c>ORIGIN</c> of the plate, the mapping of analog
    /// channels (<c>FORCE_PLATFORM:CHANNEL</c>), and the <c>ZERO</c> frame
    /// range over which the unloaded baseline of the signals is averaged.
    /// All of these are mapped onto the fields of this class.
    /// </para>
    /// <para>
    /// The per-type channel conventions follow the C3D specification:
    /// <list type="bullet">
    /// <item><c>TYPE_1</c>: 6 channels; the channels directly yield the
    /// three forces, the center of pressure and the free moment about Z
    /// (channel scales having been applied upstream); the remaining
    /// moments are reconstructed as <c>M = F × CoP − Tz</c>.</item>
    /// <item><c>TYPE_2</c>: 6 channels; the channels directly yield the
    /// three forces and the three moments (channel scales having been
    /// applied upstream); the moments are transported to the
    /// working-surface center with <c>M += F × ORIGIN</c> and the center
    /// of pressure is derived from them.</item>
    /// <item><c>TYPE_3</c> (e.g. Kistler plates): 8 channels; the forces
    /// are summed from the corner gauges, the moments are computed
    /// analytically from the gauge geometry stored in
    /// <see cref="Origin"/>, and the center of pressure derived from
    /// those moments is refined with the vendor polynomial correction
    /// <see cref="KistlerCorrection"/>.</item>
    /// <item><c>TYPE_4</c>: 6 channels; mechanically and electrically
    /// identical to <c>TYPE_2</c> but scaled with the entire cross-talk
    /// calibration matrix, and processed here exactly like
    /// <c>TYPE_2</c>.</item>
    /// </list>
    /// </para>
    /// <para>
    /// The <see cref="Channels"/> list is expected to reference the
    /// <see cref="C3dAnalogChannel"/> instances assigned to this plate, in
    /// the order given by <c>FORCE_PLATFORM:CHANNEL</c>. Computations
    /// assume the channel data expresses calibrated physical values
    /// (scaled data).
    /// </para>
    /// </remarks>
    /// <seealso href="https://tss-22.github.io/SHARP3D/c3d_docs/c3d-general.html">
    /// SHARP3D documentation — General informations about the C3D format
    /// </seealso>
    /// <seealso href="https://tss-22.github.io/SHARP3D/c3d_docs/toc.html">
    /// SHARP3D documentation — C3D parameter reference (incl. FORCE_PLATFORM:*)
    /// </seealso>
    /// <seealso href="https://www.c3d.org/HTML/Documents/forceplatformtype.htm">
    /// C3D User Guide — FORCE_PLATFORM:TYPE (definitions of TYPE-1 to TYPE-4)
    /// </seealso>
    public class C3dForceplate
    {
        /// <summary>
        /// The <c>FORCE_PLATFORM:CAL_MATRIX</c> of the plate: the 6×6
        /// cross-talk matrix converting de-zeroed channel samples into
        /// forces (rows 0–2) and moments (rows 3–5).
        /// </summary>
        /// <remarks>
        /// Used only for <c>TYPE_4</c> plates (see
        /// <see cref="ComputeFrameData"/>): <c>TYPE_1</c> and
        /// <c>TYPE_2</c> rely on the channel scale factors having been
        /// applied upstream, and the <c>TYPE_3</c> computations are
        /// analytical and do not involve the matrix. The default empty
        /// array is therefore valid as long as no <c>TYPE_4</c> plate is
        /// processed.
        /// </remarks>
        public float[,] CalibrationMatrix = new float[,] { };
        /// <summary>
        /// The <c>FORCE_PLATFORM:CORNERS</c> of the plate: the four corner
        /// positions of the sensing surface, expressed in the global
        /// coordinate system of the capture and in the point unit of the
        /// file (commonly millimetres).
        /// </summary>
        public Vector3[] Corners = new Vector3[4];
        /// <summary>
        /// The <c>FORCE_PLATFORM:ORIGIN</c> of the plate: the position of
        /// the force plate coordinate system origin (the vendor's
        /// measurement reference point) relative to the center of the
        /// working surface defined by the <see cref="Corners"/>, in the
        /// file's point unit.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Its role in the computations depends on the plate type (see
        /// <see cref="ComputeFrameData"/>): for <c>TYPE_2</c> and
        /// <c>TYPE_4</c>, it is the offset used to transport the measured
        /// moments to the working-surface center
        /// (<c>M += F × Origin</c>); for <c>TYPE_3</c> (Kistler), the x/y
        /// components encode the gauge positions of the analytical moment
        /// equations and the z component the plate thickness correction —
        /// a different semantic than the reference-point offset,
        /// following ezc3d's implementation. It is unused for
        /// <c>TYPE_1</c>.
        /// </para>
        /// <para>
        /// Per the C3D specification, the plate coordinate system z-axis
        /// conventionally points downward, so the z component is
        /// typically negative; sign conventions vary between plate types
        /// and vendors and should be validated against reference data.
        /// </para>
        /// </remarks>
        public Vector3 Origin = new Vector3();
        /// <summary>
        /// The <c>FORCE_PLATFORM:TYPE</c> of the plate, determining the
        /// number of channels and which quantities can be computed
        /// (see the class remarks for the per-type conventions).
        /// </summary>
        public ForceplateType Type = ForceplateType.UNKNOWN;
        /// <summary>
        /// The <c>FORCE_PLATFORM:ZERO</c> frame range: the inclusive frame
        /// interval during which the plate is unloaded, used to average a
        /// baseline (zero offset) per channel before computing forces.
        /// </summary>
        public (int Start, int Stop) Zero = (0, 0);
        /// <summary>
        /// The analog channels assigned to this plate by
        /// <c>FORCE_PLATFORM:CHANNEL</c>, in channel order. The number of
        /// relevant channels depends on <see cref="Type"/> (6 or 8).
        /// </summary>
        public List<C3dAnalogChannel> Channels = new List<C3dAnalogChannel>();
        /// <summary>
        /// Vendor polynomial coefficients correcting the center of pressure of a
        /// <c>TYPE_3</c> (Kistler) force plate, as documented by Kistler and
        /// reproduced by the
        /// <see href="https://github.com/pyomeca/ezc3d/blob/dev/src/modules/ForcePlatforms.cpp">ezc3d</see>
        /// library.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Only used when <see cref="Type"/> is <see cref="ForceplateType.TYPE_3"/>.
        /// The coefficients are applied in
        /// <see cref="ComputeFrameData"/> to the raw center of pressure derived
        /// from the gauge moments; the corrected center of pressure remains
        /// relative to the center of the working surface:
        /// </para>
        /// <para>
        /// <c>
        /// xOffset = (CorrectionX[0]·y⁴ + CorrectionX[1]·y² + CorrectionX[2])·x³
        ///         + (CorrectionX[3]·y⁴ + CorrectionX[4]·y² + CorrectionX[5])·x<br/>
        /// yOffset = (CorrectionY[0]·x⁴ + CorrectionY[1]·x² + CorrectionY[2])·y³
        ///         + (CorrectionY[3]·x⁴ + CorrectionY[4]·x² + CorrectionY[5])·y
        /// </c>
        /// </para>
        /// <para>
        /// where (x, y) is the raw, plate-relative center of pressure. Each
        /// correction component encodes two cubic polynomial profiles whose
        /// coefficients are themselves quadratic in the transverse coordinate —
        /// a structure characteristic of the Kistler 4-corner-gauge geometry,
        /// not an arbitrary polynomial fit.
        /// </para>
        /// <para>
        /// The default all-zero value leaves the raw center of pressure
        /// uncorrected (both offsets evaluate to 0). The coefficients are
        /// vendor-specific constants obtained from Kistler's documentation;
        /// computing them per file from the FORCE_PLATFORM parameters is not
        /// possible, as the C3D format does not store them.
        /// </para>
        /// <para>
        /// The offsets are subtracted after the moments are computed — i.e.
        /// they correct the moment-derived position itself, not a
        /// pre-correction baseline — matching Kistler's documentation and the
        /// interpretation agreed in
        /// <see href="https://github.com/pyomeca/ezc3d/issues/253">ezc3d#253</see>.
        /// </para>
        /// </remarks>
        public (Vector6 CorrectionX, Vector6 CorrectionY) KistlerCorrection = (new Vector6(), new Vector6());
        /// <summary>
        /// Initializes an empty, unidentified force plate.
        /// </summary>
        public C3dForceplate() { }

        /// <summary>
        /// Computes the centroid of the plate surface as the average of the
        /// four <see cref="Corners"/>, expressed in the file's point unit.
        /// </summary>
        /// <returns>The plate centroid (average of the four corners).</returns>
        public Vector3 GetVertexCentroid()
        {
            Vector3 centroid = new Vector3 {
                X = 0.0f,
                Y = 0.0f,
                Z = 0.0f 
            };

            // Compute average
            for (int idCorner = 0; idCorner < 4; idCorner++)
            {
                centroid.X = centroid.X + Corners[idCorner].X;
                centroid.Y = centroid.Y + Corners[idCorner].Y;
                centroid.Z = centroid.Z + Corners[idCorner].Z;
            }
            //Normalize centroid
            for (int idAxis = 0; idAxis < 3; idAxis++)
            {
                centroid[idAxis] = centroid[idAxis] / 4;
            }

            return centroid;
        }

        /// <summary>
        /// Computes the per-channel zero offsets by averaging the channel
        /// data over the unloaded frame range <see cref="Zero"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// For plate types with 6 channels (<c>TYPE_1</c>, <c>TYPE_2</c>,
        /// <c>TYPE_4</c>) only the first 6 entries are filled; for the
        /// 8-channel <c>TYPE_3</c> all 8 entries are filled. Unsupported or
        /// unknown plate types produce an all-zero array.
        /// </para>
        /// <para>
        /// The <see cref="Zero"/> range is inclusive on both ends: the
        /// averaging divisor is <c>Zero.Stop - Zero.Start + 1</c>, i.e. the
        /// number of frames in the range. Entries beyond the channel count
        /// of the plate type are always zero, so they divide harmlessly.
        /// </para>
        /// </remarks>
        /// <returns>
        /// An 8-element array where each element is the averaged baseline of
        /// the corresponding channel (elements beyond the channel count of
        /// the plate type are zero).
        /// </returns>
        public float[] GetZeroOffsets()
        {
            float[] offset = new float[8];

            for (int idFrame = Zero.Start; idFrame <= Zero.Stop; idFrame++)
            {
                switch (Type)
                {
                    // TYPE_1, TYPE_2 and TYPE_4 have 6 channels
                    case ForceplateType.TYPE_1:
                    case ForceplateType.TYPE_2:
                    case ForceplateType.TYPE_4:
                        for (int idChannel = 0; idChannel < 6; idChannel++)
                        {
                            offset[idChannel] = offset[idChannel] + Channels[idChannel].Data[idFrame];
                        }
                        break;
                    // TYPE_3 has 8 channels
                    case ForceplateType.TYPE_3:
                        for (int idChannel = 0; idChannel < 8; idChannel++)
                        {
                            offset[idChannel] = offset[idChannel] + Channels[idChannel].Data[idFrame];
                        }
                        break;
                    // UNKNOWN and unsupported plate, do nothing
                    default:
                        break;
                }
            }
            // Compute average
            for (int i = 0; i < 8; i++)
            {
                offset[i] = offset[i] / ((Zero.Stop - Zero.Start) + 1); // +1 because the range is inclusive
            }
            return offset;
        }

        /// <summary>
        /// Computes the force, moment, center of pressure and free moment
        /// produced by the plate for a single frame, re-computing the zero
        /// offsets first.
        /// </summary>
        /// <remarks>
        /// Because the zero offsets are recomputed on every call, callers
        /// processing whole trials should prefer <see cref="GetData"/>,
        /// which computes them once. The returned quantities are expressed
        /// in the plate channel coordinate system, referenced to the center
        /// of the working surface (see <see cref="ComputeFrameData"/> for
        /// details and for placement in the global frame).
        /// </remarks>
        /// <param name="idFrame">Index of the frame to compute, indexing into each channel's <see cref="C3dAnalogChannel.Data"/>.</param>
        /// <returns>
        /// The ground reaction force, moment, center of pressure and free
        /// moment for the frame, as computed by
        /// <see cref="ComputeFrameData"/>.
        /// </returns>
        public (Vector3 Force, Vector3 Moment, Vector3 CenterOfPressure, Vector3 FreeMomentZ) GetFrameData(int idFrame)
        {
            float[] zeroValues = GetZeroOffsets();
            return ComputeFrameData(idFrame, zeroValues);
        }

        /// <summary>
        /// Computes the force, moment, center of pressure and free moment
        /// of the plate for every frame of the trial.
        /// </summary>
        /// <remarks>
        /// The frame count is taken from the data length of the first
        /// channel; the zero offsets are computed once and reused for all
        /// frames. If <see cref="Type"/> is <see cref="ForceplateType.UNKNOWN"/>,
        /// an empty result is returned without touching the channels. All
        /// quantities are expressed in the plate channel coordinate system,
        /// referenced to the center of the working surface (see
        /// <see cref="ComputeFrameData"/> for details and for placement in
        /// the global frame).
        /// </remarks>
        /// <returns>
        /// A <see cref="ForceplateData"/> whose per-frame lists of force,
        /// moment, center of pressure and free moment all have one entry
        /// per frame (or are empty for an unknown plate type).
        /// </returns>
        public ForceplateData GetData()
        {
            ForceplateData data = new ForceplateData();
            float[] zeroValues = GetZeroOffsets();
            Vector3 tempForce = new Vector3();
            Vector3 tempMoment = new Vector3();
            Vector3 tempCop = new Vector3();
            Vector3 tempFreeMomentZ = new Vector3();

            // If UNKNOWN just return empty data
            if (Type != ForceplateType.UNKNOWN)
            {
                for (int idFrame = 0; idFrame < Channels[0].Data.Count; idFrame++)
                {
                    (tempForce, tempMoment, tempCop, tempFreeMomentZ) = ComputeFrameData(idFrame, zeroValues);
                    data.Force.Add(tempForce);
                    data.Moment.Add(tempMoment);
                    data.CenterOfPressure.Add(tempCop);
                    data.FreeMomentZ.Add(tempFreeMomentZ);
                }
            }
            return data;
        }

        /// <summary>
        /// Computes the ground reaction force, moment, center of pressure
        /// and free moment of the plate for a single frame, following the
        /// processing conventions of the
        /// <see href="https://github.com/pyomeca/ezc3d/blob/dev/src/modules/ForcePlatforms.cpp">ezc3d</see>
        /// library (MIT licensed).
        /// </summary>
        /// <remarks>
        /// <para>
        /// All returned quantities are expressed in a single, consistent
        /// reference frame: the plate channel coordinate system, referenced
        /// to the center of the working surface. No rotation or translation
        /// into the global frame is applied. To place the results in the
        /// capture volume, combine them with
        /// <see cref="GetRotationToGlobal"/> (or any user-supplied transform):
        /// <list type="bullet">
        /// <item><c>Force</c> and <c>Moment</c> are free vectors: apply the
        /// transform basis only.</item>
        /// <item><c>CenterOfPressure</c> is a point: apply the full
        /// transform (basis and translation).</item>
        /// </list>
        /// Note that the channel-frame z-axis conventionally points downward
        /// while the basis built by <see cref="GetRotationToGlobal"/> follows
        /// the corner ordering of the file; the C3D specification states
        /// that this ordering provides the rotational alignment between the
        /// two systems, which should be verified per vendor.
        /// </para>
        /// <para>
        /// Per-type pipeline:
        /// <list type="bullet">
        /// <item><c>TYPE_1</c>: forces, center of pressure and free moment
        /// are read directly from the six channels (channel scales having
        /// been applied upstream); the moment is reconstructed as
        /// <c>M = F × CoP − Tz</c>. ORIGIN is not used: the reconstruction
        /// is referenced to the working-surface center, which is exact
        /// because the TYPE-1 ORIGIN has only a vertical component.</item>
        /// <item><c>TYPE_3</c> (Kistler): the forces are summed from the
        /// corner gauges; the moments are computed analytically from the
        /// plate geometry stored in <see cref="Origin"/> (x/y gauge
        /// positions, z thickness offset applied as <c>F × (0, 0, Origin.Z)</c>);
        /// the center of pressure receives a vendor polynomial correction
        /// (<see cref="KistlerCorrection"/>), following
        /// <see href="https://github.com/pyomeca/ezc3d/issues/253">ezc3d's
        /// discussion of the Kistler documentation</see>.</item>
        /// <item><c>TYPE_2</c>: forces and moments read directly from the
        /// six channels (the calibration matrix is not applied, per the
        /// C3D convention that TYPE-2 scaling is carried by the
        /// ANALOG:SCALE factors); the reference point is translated to the
        /// working surface with <c>M += F × Origin</c>.</item>
        /// <item><c>TYPE_4</c>: as TYPE_2, with the 6×6
        /// <see cref="CalibrationMatrix"/> applied to the raw
        /// channel 6-vector first.</item>
        /// </list>
        /// </para>
        /// <para>
        /// For types 2, 3 and 4, the center of pressure is derived from
        /// the origin-applied moments as <c>CoP_x = −My / Fz</c>,
        /// <c>CoP_y = Mx / Fz</c>, and the free moment is extracted as
        /// <c>Tz = M − F × (−CoP)</c>, so that the moment and free moment
        /// remain mutually consistent.
        /// </para>
        /// <para>
        /// The center of pressure is mathematically undefined when Fz is
        /// zero (e.g. unloaded frames), for which the division produces a
        /// non-finite value.
        /// </para>
        /// </remarks>
        /// <param name="idFrame">Index of the frame to compute, indexing into each channel's <see cref="C3dAnalogChannel.Data"/> and into <paramref name="zeroValues"/>.</param>
        /// <param name="zeroValues">Per-channel zero offsets, as returned by <see cref="GetZeroOffsets"/>.</param>
        /// <returns>
        /// A tuple whose elements are, in order:
        /// <list type="bullet">
        /// <item><c>Force</c> — the ground reaction force, in the plate channel frame.</item>
        /// <item><c>Moment</c> — the moment about the working-surface center, in the plate channel frame.</item>
        /// <item><c>CenterOfPressure</c> — the center of pressure relative to the working-surface center, in the plate channel frame (left uncorrected for <c>TYPE_3</c> plates whose <see cref="KistlerCorrection"/> coefficients are zero).</item>
        /// <item><c>FreeMomentZ</c> — the free (torsional) moment about the center of pressure; only its Z component is populated.</item>
        /// </list>
        /// </returns>
        private (
            Vector3 Force,
            Vector3 Moment, 
            Vector3 CenterOfPressure,
            Vector3 FreeMomentZ) 
            ComputeFrameData(int idFrame, float[] zeroValues)
        {
            // from https://github.com/pyomeca/ezc3d/blob/dev/src/modules/ForcePlatforms.cpp. Thanks a lot to the author(s).
            Vector3 force = Vector3.Zero;
            Vector3 moment = Vector3.Zero;
            Vector3 cop = Vector3.Zero;
            Vector3 freeMomentZ = Vector3.Zero;

            if (Type != ForceplateType.UNKNOWN)
            {
                if (Type == ForceplateType.TYPE_1)
                {
                    // Force
                    force.X = Channels[0].Data[idFrame] - zeroValues[0];
                    force.Y = Channels[1].Data[idFrame] - zeroValues[1];
                    force.Z = Channels[2].Data[idFrame] - zeroValues[2];

                    // Center of Pressure
                    cop.X = Channels[3].Data[idFrame] - zeroValues[3];
                    cop.Y = Channels[4].Data[idFrame] - zeroValues[4];

                    // Moment
                    freeMomentZ.Z = Channels[5].Data[idFrame] - zeroValues[5];

                    moment = Vector3.Cross(force, cop) - freeMomentZ;
                }
                else if (Type == ForceplateType.TYPE_3)
                {
                    force.X = (Channels[0].Data[idFrame] - zeroValues[0]) + (Channels[1].Data[idFrame] - zeroValues[1]);
                    force.Y = (Channels[2].Data[idFrame] - zeroValues[2]) + (Channels[3].Data[idFrame] - zeroValues[3]);
                    force.Z = (Channels[4].Data[idFrame] - zeroValues[4]) +
                        (Channels[5].Data[idFrame] - zeroValues[5]) +
                        (Channels[6].Data[idFrame] - zeroValues[6]) +
                        (Channels[7].Data[idFrame] - zeroValues[7]);

                    moment.X = Origin[1] * ((Channels[4].Data[idFrame] - zeroValues[4]) +
                        (Channels[5].Data[idFrame] - zeroValues[5]) -
                        (Channels[6].Data[idFrame] - zeroValues[6]) -
                        (Channels[7].Data[idFrame] - zeroValues[7])
                        );
                    moment.Y = Origin[0] * ((Channels[5].Data[idFrame] - zeroValues[5]) +
                        (Channels[6].Data[idFrame] - zeroValues[6]) -
                        (Channels[4].Data[idFrame] - zeroValues[4]) -
                        (Channels[7].Data[idFrame] - zeroValues[7])
                        );
                    moment.Z = Origin[1] * (
                        (Channels[1].Data[idFrame] - zeroValues[1]) -
                        (Channels[0].Data[idFrame] - zeroValues[0])
                        ) +
                        Origin[0] * (
                        (Channels[2].Data[idFrame] - zeroValues[2]) -
                        (Channels[3].Data[idFrame] - zeroValues[3])
                        );
                    moment = moment + Vector3.Cross(force, new Vector3(0, 0, Origin[2]));
                }
                // TYPE 2 and TYPE 4
                else if (Type == ForceplateType.TYPE_2) 
                {
                    force.X = Channels[0].Data[idFrame] - zeroValues[0];
                    force.Y = Channels[1].Data[idFrame] - zeroValues[1];
                    force.Z = Channels[2].Data[idFrame] - zeroValues[2];

                    moment.X =Channels[3].Data[idFrame] - zeroValues[3];
                    moment.Y =Channels[4].Data[idFrame] - zeroValues[4];
                    moment.Z =Channels[5].Data[idFrame] - zeroValues[5];
                    
                    moment = moment + Vector3.Cross(force, Origin);
                }
                else
                {
                    for (int idChannel = 0; idChannel < 6; idChannel++)
                    {
                        force.X = force.X + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[0, idChannel]);
                        force.Y = force.Y + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[1, idChannel]);
                        force.Z = force.Z + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[2, idChannel]);

                        moment.X = moment.X + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[3, idChannel]);
                        moment.Y = moment.Y + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[4, idChannel]);
                        moment.Z = moment.Z + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[5, idChannel]);
                    }
                    moment = moment + Vector3.Cross(force, Origin);
                }
            }
            if(
                (Type == ForceplateType.TYPE_2) ||
                (Type == ForceplateType.TYPE_3) ||
                (Type == ForceplateType.TYPE_4)
                )
            {
                cop.X = -moment.Y / force.Z;
                cop.Y = moment.X / force.Z;
            }
            // As per https://github.com/pyomeca/ezc3d/blob/dev/src/modules/ForcePlatforms.cpp:
            // The following was based on
            // https://nbviewer.org/github/BMClab/BMC/blob/master/notebooks/KistlerForcePlateCalculation.ipynb
            // This file being unavailable as of now, a probable fallback would be
            // https://github.com/BMClab/BMC/blob/master/notebooks/kistler_force_plate_calculation.py
            // With th difference that offset are added after being computed,
            // which correspond to the actual documentation provided by Kistler,
            // as discussed in here: https://github.com/pyomeca/ezc3d/issues/253
            if (Type == ForceplateType.TYPE_3)
            {
                float xOffset = (float)((
                    KistlerCorrection.CorrectionX[0] * Math.Pow(cop.Y, 4) +
                    KistlerCorrection.CorrectionX[1] * Math.Pow(cop.Y, 2) +
                    KistlerCorrection.CorrectionX[2]) * Math.Pow(cop.X, 3)
                    + (
                    KistlerCorrection.CorrectionX[3] * Math.Pow(cop.Y, 4) +
                    KistlerCorrection.CorrectionX[4] * Math.Pow(cop.Y, 2) +
                    KistlerCorrection.CorrectionX[5]) * cop.X
                    );
                float yOffset = (float)((
                    KistlerCorrection.CorrectionY[0] * Math.Pow(cop.X, 4) +
                    KistlerCorrection.CorrectionY[1] * Math.Pow(cop.X, 2) +
                    KistlerCorrection.CorrectionY[2]) * Math.Pow(cop.Y, 3)
                    + (
                    KistlerCorrection.CorrectionY[3] * Math.Pow(cop.X, 4) +
                    KistlerCorrection.CorrectionY[4] * Math.Pow(cop.X, 2) +
                    KistlerCorrection.CorrectionY[5]) * cop.Y
                    );

                cop.X = cop.X - xOffset;
                cop.Y = cop.Y - yOffset;                
            }
            if (
                (Type == ForceplateType.TYPE_2) ||
                (Type == ForceplateType.TYPE_3) ||
                (Type == ForceplateType.TYPE_4)
                )
            {
                freeMomentZ = moment - Vector3.Cross(force, -1 * cop);
            }
            return (
                force,
                moment,
                cop,
                freeMomentZ
            );
        }

        /// <summary>
        /// Builds the rotation from the plate-local coordinate system to the
        /// global capture coordinate system, from the plate
        /// <see cref="Corners"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The plate-local frame is constructed as follows:
        /// <list type="number">
        /// <item>The local Z axis is the normalized normal of the plate
        /// plane, obtained from the cross product of the two diagonals
        /// (corners 0→2 and 1→3).</item>
        /// <item>The local origin is the plate centroid (average of the
        /// corners, see <see cref="GetVertexCentroid"/>).</item>
        /// <item>The local X axis is the edge from corner 0 to corner 1,
        /// orthogonalized against the local Z axis.</item>
        /// <item>The local Y axis completes the right-handed frame as
        /// <c>Z × X</c>.</item>
        /// </list>
        /// This construction assumes the corners are ordered consecutively
        /// around the plate perimeter, so that corner pairs (0, 2) and
        /// (1, 3) are the diagonals.
        /// </para>
        /// <para>
        /// The returned <see cref="Transform3d"/> combines this basis with
        /// the centroid as its translation. Basis and translation are both
        /// expressed in the file's point unit.
        /// </para>
        /// </remarks>
        /// <returns>
        /// A transform whose basis maps plate-local axis directions to the
        /// global frame, positioned at the plate centroid.
        /// </returns>
        public Transform3d GetRotationToGlobal()
        {
            // COMPUTE NORMALIZED AND OTHROGONAL COORDINATE SYSTEM OF THE FORCEPLATE PLANE
            // 1. Compute normal of diagonal: Z axis
            Vector3 p0p2 = new Vector3(
                Corners[2].X - Corners[0].X,
                Corners[2].Y - Corners[0].Y,
                Corners[2].Z - Corners[0].Z
                );
            Vector3 p1p3 = new Vector3(
                Corners[3].X - Corners[1].X,
                Corners[3].Y - Corners[1].Y,
                Corners[3].Z - Corners[1].Z
                );
            Vector3 C_fp_z = Vector3.Normalize(Vector3.Cross(p0p2, p1p3));

            // 2. Compute origin of the coordinate system: O
            Vector3 centroid_fp = GetVertexCentroid();

            // 3. Get first plan axis: X axis
            Vector3 p0p1 = new Vector3(
                Corners[1].X - Corners[0].X,
                Corners[1].Y - Corners[0].Y,
                Corners[1].Z - Corners[0].Z
                );
            Vector3 C_fp_x = Vector3.Normalize((p0p1 - (Vector3.Dot(C_fp_z, p0p1)) * C_fp_z)); 

            // 4. Get second axis: Y axis
            Vector3 C_fp_y = Vector3.Normalize(Vector3.Cross(C_fp_z, C_fp_x)); 

            // COMPUTE ROTATION MATRIX FORCEPLATE --> GLOBAL
            Basis3d bassis_fp = new Basis3d {
                X = C_fp_x,
                Y = C_fp_y,
                Z = C_fp_z }; // columns = local axes

            return new Transform3d { Basis = bassis_fp, Centroid = centroid_fp };
        }
    }
}
