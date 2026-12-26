namespace GeodesicGrid
{
    /// <summary>
    /// The three directions at the front of a cell, in which it has its children.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For the pentagons these are real directions: Up is toward the north pole, Down is toward the south pole, and
    /// Straight goes around the planet. The finer cells take over the directions of the pentagon they descend
    /// from, so there they are only approximately right.
    /// </para>
    /// <para>
    /// The numbers matter: they are part of the formula for the number of a cell.
    /// </para>
    /// </remarks>
    public enum ChildType : byte
    {
        /// <summary>Toward the south pole.</summary>
        Down = 0,

        /// <summary>Around the planet, between Up and Down.</summary>
        Straight = 1,

        /// <summary>Toward the north pole.</summary>
        Up = 2,
    }

    /// <summary>
    /// Extra methods for <see cref="ChildType"/>.
    /// </summary>
    public static class ChildTypeExtensions
    {
        /// <summary>
        /// Swaps Up and Down. Straight stays Straight.
        /// </summary>
        public static ChildType Flip(this ChildType dir)
        {
            if (dir == ChildType.Straight)
            {
                return ChildType.Straight;
            }

            return dir == ChildType.Down ? ChildType.Up : ChildType.Down;
        }
    }
}
