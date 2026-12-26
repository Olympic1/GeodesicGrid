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

        private sealed class AppendIterator<T> : AppendPrependIterator<T>
        {
            public AppendIterator(IEnumerable<T> sequence, T element) : base(sequence, element) { }
        }

        private sealed class PrependIterator<T> : AppendPrependIterator<T>
        {
            public PrependIterator(IEnumerable<T> sequence, T element) : base(sequence, element) { }
        }

        private abstract class AppendPrependIterator<T> : IEnumerable<T>
        {
            private readonly T element;
            private readonly IEnumerable<T> sequence;

            protected AppendPrependIterator(IEnumerable<T> sequence, T element)
            {
                if (sequence == null)
                {
                    throw new ArgumentNullException("sequence");
                }

                this.element = element;
                this.sequence = sequence;
            }

            public IEnumerator<T> GetEnumerator()
            {
                // After many calls in a row, sequences are wrapped in each other like nesting dolls. Unwrap them all here
                // in one loop, which is much faster than having each one enumerate the next.
                var appends = new Stack<AppendPrependIterator<T>>();
                IEnumerable<T> seq = this;

                while (true)
                {
                    var iterator = seq as AppendPrependIterator<T>;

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
                        yield return iterator.element;
                    }

                    seq = iterator.sequence;
                }

                foreach (var e in seq)
                {
                    yield return e;
                }

                while (appends.Count > 0)
                {
                    yield return appends.Pop().element;
                }
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }
        }
    }
}
