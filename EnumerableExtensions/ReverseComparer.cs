using System.Collections.Generic;

namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Turns a comparison around, so that the highest comes first.
    /// </summary>
    /// <param name="comparer">The normal comparison, that is turned around.</param>
    internal sealed class ReverseComparer<T>(IComparer<T> comparer) : IComparer<T>
    {
        /// <summary>
        /// Compares two values the other way around: positive if x is the lowest, negative if x is the highest, 0 if they are equal.
        /// </summary>
        public int Compare(T x, T y)
        {
            int comparison = comparer.Compare(x, y);

            if (comparison < 0)
            {
                return 1;
            }

            if (comparison > 0)
            {
                return -1;
            }

            return 0;
        }
    }
}