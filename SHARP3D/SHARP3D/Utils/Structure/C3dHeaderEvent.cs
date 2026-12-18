using SHARP3D.Utils.Enum;

namespace SHARP3D.IO.Header
{
    // TODO: Implement methods to curate the eventLabel. Don't know where to put it.
    /// <summary>
    /// Represents an event in a C3D file header, including its time, display flag, and label.
    /// </summary>
    public class C3dFileHeaderEvent : IEquatable<C3dFileHeaderEvent>
    {
        /// <summary>
        /// The time at which the event occurs.
        /// </summary>
        public float EventTime;
        /// <summary>
        /// Specifies the <see cref="HeaderEventFlag"/> for the event. 
        /// </summary>
        public HeaderEventFlag DisplayFlag;
        /// <summary>
        /// Specifies the label associated with the event. It is either a 2 or 4 character string of ASCII character depending on the C3D file version.
        /// </summary>
        public string EventLabel;

        /// <summary>
        /// Determines whether the current <see cref="C3dFileHeaderEvent"/> instance is equal to another <see cref="C3dFileHeaderEvent"/> instance.
        /// </summary>
        /// <param name="other">The <see cref="C3dFileHeaderEvent"/> instance to compare with the current instance.</param>
        /// <returns>True if the current instance is equal to the <paramref name="other"/> parameter; otherwise, false.</returns>
        public bool Equals(C3dFileHeaderEvent other)
        {
            return EventTime == other.EventTime &&
                   DisplayFlag == other.DisplayFlag &&
                   string.Equals(EventLabel, other.EventLabel);
        }

        /// <summary>
        /// Determines whether the current <see cref="C3dFileHeaderEvent"/> instance is equal to a specified object.
        /// </summary>
        /// <param name="obj">The object to compare with the current instance.</param>
        /// <returns>True if the current instance is equal to the <paramref name="obj"/> parameter; otherwise, false.</returns>
        public override bool Equals(object obj)
        {
            return obj is C3dFileHeaderEvent other && Equals(other);
        }

        /// <summary>
        /// Returns the hash code for the current <see cref="C3dFileHeaderEvent"/> instance.
        /// </summary>
        /// <returns>A 32-bit signed integer hash code.</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + EventTime.GetHashCode();
                hash = hash * 23 + DisplayFlag.GetHashCode();
                hash = hash * 23 + (EventLabel?.GetHashCode() ?? 0);
                return hash;
            }
        }

        /// <summary>
        /// Determines whether two specified <see cref="C3dFileHeaderEvent"/> instances are equal.
        /// </summary>
        /// <param name="left">The first <see cref="C3dFileHeaderEvent"/> instance to compare.</param>
        /// <param name="right">The second <see cref="C3dFileHeaderEvent"/> instance to compare.</param>
        /// <returns>True if <paramref name="left"/> and <paramref name="right"/> are equal; otherwise, false.</returns>
        public static bool operator ==(C3dFileHeaderEvent left, C3dFileHeaderEvent right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two specified <see cref="C3dFileHeaderEvent"/> instances are not equal.
        /// </summary>
        /// <param name="left">The first <see cref="C3dFileHeaderEvent"/> instance to compare.</param>
        /// <param name="right">The second <see cref="C3dFileHeaderEvent"/> instance to compare.</param>
        /// <returns>True if <paramref name="left"/> and <paramref name="right"/> are not equal; otherwise, false.</returns>
        public static bool operator !=(C3dFileHeaderEvent left, C3dFileHeaderEvent right)
        {
            return !left.Equals(right);
        }
    }
}