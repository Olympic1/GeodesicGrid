using System;
using System.Collections.Generic;

namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Walks through a sequence in pairs of two elements next to each other, like the edges between points.
    /// </summary>
    public static class EdgesEx
    {
        /// <summary>
        /// Returns each element together with the next one: A, B, C gives (A, B), (B, C).
        /// </summary>
        public static IEnumerable<Pair<T>> Edges<T>(this IEnumerable<T> sequence)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            return EdgesImpl(sequence);
        }

        /// <summary>
        /// The same as <see cref="Edges"/>, but closes the circle: A, B, C gives (A, B), (B, C), (C, A).
        /// </summary>
        public static IEnumerable<Pair<T>> EdgesCircular<T>(this IEnumerable<T> sequence)
        {
            return sequence.RepeatFirstOrEmpty().Edges();
        }

        /// <summary>
        /// Does the actual work of <see cref="Edges"/>.
        /// </summary>
        /// <remarks>
        /// It is separate, because a method with "yield" only starts running when somebody enumerates the result.
        /// This way Edges() reports a missing sequence immediately.
        /// </remarks>
        private static IEnumerable<Pair<T>> EdgesImpl<T>(IEnumerable<T> sequence)
        {
            using IEnumerator<T> enumerator = sequence.GetEnumerator();

            if (!enumerator.MoveNext())
            {
                yield break;
            }

            T previous = enumerator.Current;

            while (enumerator.MoveNext())
            {
                T current = enumerator.Current;
                yield return new Pair<T>(previous, current);
                previous = current;
            }
        }
    }
}