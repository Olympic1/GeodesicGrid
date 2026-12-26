using System;
using System.Collections.Generic;

namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Adds one element at the end or the start of a sequence.
    /// </summary>
    /// <remarks>
    /// NOT COMPILED: see GeodesicGrid.csproj. System.Linq has had the same methods since KSP 1.8 (.NET 4.x),
    /// and those are used now.
    /// </remarks>
    public static class AppendPrepend
    {
        /// <summary>
        /// Returns the sequence followed by the element.
        /// </summary>
        public static IEnumerable<T> Append<T>(this IEnumerable<T> sequence, T element)
        {
            return new AppendIterator<T>(sequence, element);
        }

        /// <summary>
        /// Returns the element followed by the sequence.
        /// </summary>
        public static IEnumerable<T> Prepend<T>(this IEnumerable<T> sequence, T element)
        {
            return new PrependIterator<T>(sequence, element);
        }

        /// <summary>
        /// A sequence with one element added at the end.
        /// </summary>
        private sealed class AppendIterator<T> : AppendPrependIterator<T>
        {
            /// <summary>
            /// Adds the element at the end of the sequence.
            /// </summary>
            public AppendIterator(IEnumerable<T> sequence, T element) : base(sequence, element) { }
        }

        /// <summary>
        /// A sequence with one element added at the start.
        /// </summary>
        private sealed class PrependIterator<T> : AppendPrependIterator<T>
        {
            /// <summary>
            /// Adds the element at the start of the sequence.
            /// </summary>
            public PrependIterator(IEnumerable<T> sequence, T element) : base(sequence, element) { }
        }

        /// <summary>
        /// What <see cref="AppendIterator{T}"/> and <see cref="PrependIterator{T}"/> have in common:
        /// they remember the sequence and the extra element, and put them together only when somebody enumerates them.
        /// </summary>
        private abstract class AppendPrependIterator<T> : IEnumerable<T>
        {
            /// <summary>
            /// The extra element.
            /// </summary>
            private readonly T _element;

            /// <summary>
            /// The sequence that the element is added to. This can be another AppendPrependIterator.
            /// </summary>
            private readonly IEnumerable<T> _sequence;

            /// <summary>
            /// Remembers the sequence and the extra element.
            /// </summary>
            protected AppendPrependIterator(IEnumerable<T> sequence, T element)
            {
                if (sequence == null)
                {
                    throw new ArgumentNullException("sequence");
                }

                _element = element;
                _sequence = sequence;
            }

            /// <summary>
            /// Enumerates the elements in the right order: prepended elements, the original sequence, appended elements.
            /// </summary>
            public IEnumerator<T> GetEnumerator()
            {
                // After many calls in a row, sequences are wrapped in each other like nesting dolls. Unwrap them all here
                // in one loop, which is much faster than having each one enumerate the next.
                Stack<AppendPrependIterator<T>> appends = new Stack<AppendPrependIterator<T>>();
                IEnumerable<T> seq = this;

                while (true)
                {
                    AppendPrependIterator<T> iterator = seq as AppendPrependIterator<T>;

                    if (iterator == null)
                    {
                        break;
                    }

                    if (iterator is AppendIterator<T>)
                    {
                        // Appended elements come last: keep them until the end.
                        appends.Push(iterator);
                    }
                    else // (iterator is PrependIterator<T>)
                    {
                        yield return iterator._element;
                    }

                    seq = iterator._sequence;
                }

                foreach (T e in seq)
                {
                    yield return e;
                }

                while (appends.Count > 0)
                {
                    yield return appends.Pop()._element;
                }
            }

            /// <summary>
            /// The same as <see cref="GetEnumerator"/>, for old code that does not know the type of the elements.
            /// </summary>
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }
        }
    }
}
