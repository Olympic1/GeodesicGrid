using System;
using System.Collections.Generic;

namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Repeats the first element of a sequence at the end, to close a circle: A, B, C gives A, B, C, A.
    /// </summary>
    public static class Repeat
    {
        /// <summary>
        /// Repeats the first element at the end. An empty sequence is an error.
        /// </summary>
        /// <exception cref="InvalidOperationException">The sequence is empty. Thrown when it is enumerated.</exception>
        public static IEnumerable<T> RepeatFirst<T>(this IEnumerable<T> sequence)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            return RepeatFirstImpl(sequence, true);
        }

        /// <summary>
        /// Repeats the first element at the end. An empty sequence stays empty.
        /// </summary>
        public static IEnumerable<T> RepeatFirstOrEmpty<T>(this IEnumerable<T> sequence)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            return RepeatFirstImpl(sequence, false);
        }

        /// <summary>
        /// Does the actual work of the methods above.
        /// </summary>
        /// <param name="sequence">The sequence.</param>
        /// <param name="throwOnEmpty">Whether an empty sequence is an error. If not, it stays empty.</param>
        /// <remarks>
        /// It is separate, because a method with "yield" only starts running when somebody enumerates the result.
        /// This way the methods above report a missing sequence immediately.
        /// </remarks>
        private static IEnumerable<T> RepeatFirstImpl<T>(IEnumerable<T> sequence, bool throwOnEmpty)
        {
            using IEnumerator<T> enumerator = sequence.GetEnumerator();

            if (!enumerator.MoveNext())
            {
                if (throwOnEmpty)
                {
                    throw new InvalidOperationException("Sequence is empty");
                }

                yield break;
            }

            T first = enumerator.Current;
            yield return first;

            while (enumerator.MoveNext())
            {
                yield return enumerator.Current;
            }

            yield return first;
        }
    }
}