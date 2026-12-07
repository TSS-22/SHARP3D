using SHARP3D.Utils.Enum;
using SHARP3D.Utils.Structure;
using System.Numerics;

namespace SHARP3D.Model.Data
{
    /// <summary>
    /// Represents one force platform of a C3D motion-capture file
    /// (the <c>FORCE_PLATFORM</c> parameter group and its associated
    /// analog channels), and provides computations of ground reaction
    /// forces, moments and center of pressure from the raw channel data.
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
    /// <item><c>TYPE_1</c>: 6 channels; the calibration matrix yields the
    /// three forces plus the center of pressure and <c>Mz</c>; the remaining
    /// moments are reconstructed from the forces and the center of pressure.</item>
    /// <item><c>TYPE_2</c>: 6 channels; the calibration matrix yields the
    /// three forces and the three moments; the center of pressure is derived
    /// from them.</item>
    /// <item><c>TYPE_3</c>: 8 channels (e.g. Kistler plates); only the three
    /// force components are computed — moments and center of pressure cannot
    /// be derived.</item>
    /// <item><c>TYPE_4</c>: 6 channels; mechanically and electrically
    /// identical to <c>TYPE_2</c> but scaled with the entire cross-talk
    /// calibration matrix, and processed here exactly like <c>TYPE_2</c>.</item>
    /// </list>
    /// </para>
    /// <para>
    /// The <see cref="Channels"/> list is expected to reference the
    /// <see cref="C3dAnalogChannel"/> instances assigned to this plate, in
    /// the order given by <c>FORCE_PLATFORM:CHANNEL</c>. Computations assume
    /// the channel data expresses calibrated physical values (see
    /// <see cref="C3dAnalogChannel.ScaleData"/>).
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
        /// The <c>FORCE_PLATFORM:CAL_MATRIX</c> of the plate: the coefficients
        /// converting de-zeroed channel samples into forces, moments and,
        /// for some plate types, center-of-pressure terms.
        /// </summary>
        /// <remarks>
        /// Row usage depends on <see cref="Type"/>: for the 8-channel
        /// <c>TYPE_3</c>, rows 0–7 correspond to Fx, Fy and Fz contributions
        /// of each gauge (see <see cref="ComputeFrameData"/>); for the
        /// 6-channel types, rows 0–2 yield Fx, Fy, Fz and rows 3–5 yield the
        /// type-specific remaining quantities.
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
        /// the plate's working origin (typically the center of the sensing
        /// surface) relative to the plate corners.
        /// </summary>
        /// <remarks>
        /// Not yet applied in the computations of this class.
        /// </remarks>
        public Vector3 Origin = new Vector3();
        /// <summary>
        /// The <c>FORCE_PLATFORM:TYPE</c> of the plate, determining the
        /// number of channels and which quantities can be computed
        /// (see the class remarks for the per-type conventions).
        /// </summary>
        public ForceplateType Type = ForceplateType.UNKOWN;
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
        /// Initializes an empty, unidentified force plate.
        /// </summary>
        public C3dForceplate() { }

        /// <summary>
        /// Computes the centroid of the plate surface as the average of the
        /// four <see cref="Corners"/>, expressed in the file's point unit.
        /// </summary>
        /// <returns>The plate centroid (average of the four corners).</returns>
        public Vector3 GetCentroid()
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
                    // Unkown and unsupported plate, do nothing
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
        /// Computes the force, moment and center of pressure produced by the
        /// plate for a single frame, re-computing the zero offsets first.
        /// </summary>
        /// <remarks>
        /// Because the zero offsets are recomputed on every call, callers
        /// processing whole trials should prefer <see cref="GetData"/>,
        /// which computes them once.
        /// </remarks>
        /// <param name="idFrame">Index of the frame to compute, indexing into each channel's <see cref="C3dAnalogChannel.Data"/>.</param>
        /// <returns>
        /// The ground reaction force, moment and center of pressure for the
        /// frame. For <c>TYPE_3</c> plates the moment and center of pressure
        /// are zero, as they cannot be derived from the available channels.
        /// </returns>
        public (Vector3 Force, Vector3 Moment, Vector2 CenterOfPressure) GetFrameData(int idFrame)
        {
            float[] zeroValues = GetZeroOffsets();
            return ComputeFrameData(idFrame, zeroValues);
        }

        /// <summary>
        /// Computes the force, moment and center of pressure of the plate
        /// for every frame of the trial.
        /// </summary>
        /// <remarks>
        /// The frame count is taken from the data length of the first
        /// channel; the zero offsets are computed once and reused for all
        /// frames. If <see cref="Type"/> is <see cref="ForceplateType.UNKOWN"/>,
        /// an empty result is returned without touching the channels.
        /// </remarks>
        /// <returns>
        /// A <see cref="ForceplateData"/> whose per-frame lists of force,
        /// moment and center of pressure all have one entry per frame
        /// (or are empty for an unknown plate type).
        /// </returns>
        public ForceplateData GetData()
        {
            ForceplateData data = new ForceplateData();
            float[] zeroValues = GetZeroOffsets();
            Vector3 tempForce = new Vector3();
            Vector3 tempMoment = new Vector3();
            Vector2 tempCop = new Vector2();

            // If UNKOWN just return empty data
            if (Type != ForceplateType.UNKOWN)
            {
                for (int idFrame = 0; idFrame < Channels[0].Data.Count; idFrame++)
                {
                    (tempForce, tempMoment, tempCop) = ComputeFrameData(idFrame, zeroValues);
                    data.Force.Add(tempForce);
                    data.Moment.Add(tempMoment);
                    data.CenterOfPressure.Add(tempCop);
                }
            }
            return data;
        }

        // TODO: apply origin
        /// <summary>
        /// Core computation converting the de-zeroed channel samples of one
        /// frame into force, moment and center of pressure, using the
        /// <see cref="CalibrationMatrix"/> according to <see cref="Type"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Each quantity is accumulated as the dot product of the de-zeroed
        /// channel samples and the corresponding calibration matrix row:
        /// <c>q = Σ_channels (data[ch] - zero[ch]) * cal[row, ch]</c>.
        /// </para>
        /// <para>
        /// Per-type behaviour:
        /// <list type="bullet">
        /// <item><c>TYPE_3</c> (8 channels): rows 0–7 give four Fx, two Fy
        /// and four Fz gauge contributions; moment and center of pressure
        /// remain zero.</item>
        /// <item><c>TYPE_1</c> (6 channels): rows 0–2 give Fx, Fy, Fz;
        /// rows 3–4 give the center of pressure; row 5 gives Mz; Mx and My
        /// are then reconstructed from the center of pressure and Fz
        /// (<c>My = -CoP_x * Fz</c>, <c>Mx = CoP_y * Fz</c>).</item>
        /// <item><c>TYPE_2</c> and <c>TYPE_4</c> (6 channels): rows 0–2 give
        /// Fx, Fy, Fz; rows 3–5 give Mx, My, Mz; the center of pressure is
        /// derived as <c>CoP_x = -My / Fz</c> and <c>CoP_y = Mx / Fz</c>.</item>
        /// </list>
        /// </para>
        /// <para>
        /// For <c>TYPE_2</c> and <c>TYPE_4</c>, the derived center of
        /// pressure is where the force line of action crosses the plate's
        /// moment-reference plane; it is mathematically undefined when Fz is
        /// zero (e.g. unloaded frames), for which the division produces a
        /// non-finite value. The plate <see cref="Origin"/> is not applied
        /// yet.
        /// </para>
        /// </remarks>
        /// <param name="idFrame">Index of the frame to compute.</param>
        /// <param name="zeroValues">Per-channel zero offsets, as returned by <see cref="GetZeroOffsets"/>.</param>
        /// <returns>The force, moment and center of pressure of the frame.</returns>
        private (Vector3 Force, Vector3 Moment, Vector2 CenterOfPressure) ComputeFrameData(int idFrame, float[] zeroValues)
        {
            float[] Fx = new float[] { 0.0f, 0.0f };
            float[] Fy = new float[] { 0.0f, 0.0f };
            float[] Fz = new float[] { 0.0f, 0.0f, 0.0f, 0.0f };

            float Mx = 0.0f;
            float My = 0.0f;
            float Mz = 0.0f;

            float CoPx = 0.0f;
            float CoPy = 0.0f;

            if (Type != ForceplateType.UNKOWN)
            {
                if (Type == ForceplateType.TYPE_3)
                {
                    // Force computation
                    for (int idChannel = 0; idChannel < 8; idChannel++)
                    {
                        //Fx 1, 2
                        Fx[0] = Fx[0] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[0, idChannel]);
                        // Fx 3, 4
                        Fx[1] = Fx[1] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[1, idChannel]);

                        // Fy 1, 2
                        Fy[0] = Fy[0] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[2, idChannel]);
                        // Fy 3, 4
                        Fy[1] = Fy[1] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[3, idChannel]);

                        //Fz 1
                        Fz[0] = Fz[0] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[4, idChannel]);
                        //Fz 2
                        Fz[1] = Fz[1] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[5, idChannel]);
                        //Fz 3
                        Fz[2] = Fz[2] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[6, idChannel]);
                        //Fz 4
                        Fz[3] = Fz[3] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[7, idChannel]);

                        // Can't compute Moment nor Center of Pressure
                    }
                }
                else
                {
                    // Compute from the channels
                    for (int idChannel = 0; idChannel < 6; idChannel++)
                    {
                        Fx[0] = Fx[0] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[0, idChannel]);
                        Fy[0] = Fy[0] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[1, idChannel]);
                        Fz[0] = Fz[0] + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[2, idChannel]);

                        if (Type == ForceplateType.TYPE_1)
                        {
                            // COP
                            CoPx = CoPx + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[3, idChannel]);
                            CoPy = CoPy + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[4, idChannel]);

                            // Mz
                            Mz = Mz + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[5, idChannel]);

                        }
                        else if (
                            (Type == ForceplateType.TYPE_2) ||
                            (Type == ForceplateType.TYPE_4)
                            )
                        {
                            // Moments
                            Mx = Mx + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[3, idChannel]);
                            My = My + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[4, idChannel]);
                            Mz = Mz + ((Channels[idChannel].Data[idFrame] - zeroValues[idChannel]) * CalibrationMatrix[5, idChannel]);
                        }
                    }
                    if (Type == ForceplateType.TYPE_1)
                    {
                        // "reverse engineer" Mx and My
                        //My = -(CoP_x * Fz)
                        My = -(CoPx * Fz.Sum());
                        //Mx = CoP_y * Fz
                        Mx = CoPy * Fz.Sum();

                    }
                    else if (
                        (Type == ForceplateType.TYPE_2) ||
                        (Type == ForceplateType.TYPE_4)
                            )
                    {
                        // CoP
                        //CoP_x = −My / Fz
                        CoPx = -My / Fz.Sum();
                        //CoP_y = Mx / Fz
                        CoPy = Mx / Fz.Sum();
                    }
                }
            }
            return (
                new Vector3
                {
                    X = Fx.Sum(),
                    Y = Fy.Sum(),
                    Z = Fz.Sum()
                },
                new Vector3
                {
                    X = Mx,
                    Y = My,
                    Z = Mz
                },
                new Vector2
                {
                    X = CoPx,
                    Y = CoPy
                }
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
        /// corners, see <see cref="GetCentroid"/>).</item>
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
            Vector3 centroid_fp = GetCentroid();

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
