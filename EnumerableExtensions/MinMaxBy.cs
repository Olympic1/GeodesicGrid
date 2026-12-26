using System;
using System.Collections.Generic;

namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Finds the element with the lowest or highest key, for example the nearest hit.
    /// </summary>
    /// <remarks>
    /// Min and Max of System.Linq return the lowest or highest VALUE. These methods return the element it belongs to.
    /// If several elements are equally low or high, the first one wins.
    /// </remarks>
    public static class MinMaxBy
    {
        /// <summary>
        /// Returns the element with the lowest key.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        /// <exception cref="InvalidOperationException">The sequence is empty.</exception>
        public static T MinBy<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector)
        {
            return minByImpl(sequence, selector, Comparer<TKey>.Default, true);
        }

        /// <summary>
        /// Returns the element with the highest key.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        /// <exception cref="InvalidOperationException">The sequence is empty.</exception>
        public static T MaxBy<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector)
        {
            return minByImpl(sequence, selector, new ReverseComparer<TKey>(Comparer<TKey>.Default), true);
        }

        /// <summary>
        /// Returns the element with the lowest key, using your own way of comparing keys.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        /// <param name="comparer">Decides which of two keys is the lowest.</param>
        /// <exception cref="InvalidOperationException">The sequence is empty.</exception>
        public static T MinBy<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector, IComparer<TKey> comparer)
        {
            if (comparer == null)
            {
                throw new ArgumentNullException("comparer");
            }

            return minByImpl(sequence, selector, comparer, true);
        }

        /// <summary>
        /// Returns the element with the highest key, using your own way of comparing keys.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        /// <param name="comparer">Decides which of two keys is the lowest.</param>
        /// <exception cref="InvalidOperationException">The sequence is empty.</exception>
        public static T MaxBy<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector, IComparer<TKey> comparer)
        {
            if (comparer == null)
            {
                throw new ArgumentNullException("comparer");
            }

            return minByImpl(sequence, selector, new ReverseComparer<TKey>(comparer), true);
        }

        /// <summary>
        /// Returns the element with the lowest key, or the default value (such as null) if the sequence is empty.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        public static T MinByOrDefault<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector)
        {
            return minByImpl(sequence, selector, Comparer<TKey>.Default, false);
        }

        /// <summary>
        /// Returns the element with the highest key, or the default value (such as null) if the sequence is empty.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        public static T MaxByOrDefault<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector)
        {
            return minByImpl(sequence, selector, new ReverseComparer<TKey>(Comparer<TKey>.Default), false);
        }

        /// <summary>
        /// Returns the element with the lowest key, or the default value if the sequence is empty,
        /// using your own way of comparing keys.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        /// <param name="comparer">Decides which of two keys is the lowest.</param>
        public static T MinByOrDefault<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector, IComparer<TKey> comparer)
        {
            if (comparer == null)
            {
                throw new ArgumentNullException("comparer");
            }

            return minByImpl(sequence, selector, comparer, false);
        }

        /// <summary>
        /// Returns the element with the highest key, or the default value if the sequence is empty,
        /// using your own way of comparing keys.
        /// </summary>
        /// <param name="sequence">The elements to choose from.</param>
        /// <param name="selector">Gives the key of an element: the value to compare.</param>
        /// <param name="comparer">Decides which of two keys is the lowest.</param>
        public static T MaxByOrDefault<T, TKey>(this IEnumerable<T> sequence, Func<T, TKey> selector, IComparer<TKey> comparer)
        {
            if (comparer == null)
            {
                throw new ArgumentNullException("comparer");
            }

            return minByImpl(sequence, selector, new ReverseComparer<TKey>(comparer), false);
        }

        // All methods above end up here. The highest is found as the lowest, with the comparison reversed.
        private static T minByImpl<T, TKey>(IEnumerable<T> sequence, Func<T, TKey> selector, IComparer<TKey> comparer, bool throwOnEmpty)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException("sequence");
            }

            if (selector == null)
            {
                throw new ArgumentNullException("selector");
            }

            using (var enumerator = sequence.GetEnumerator())
            {
                if (!enumerator.MoveNext())
                {
                    if (throwOnEmpty)
                    {
                        throw new InvalidOperationException("Sequence is empty");
                    }

                    return default(T);
                }

                T min = enumerator.Current;
                TKey minKey = selector(min);

                while (enumerator.MoveNext())
                {
                    T current = enumerator.Current;
                    TKey currentKey = selector(current);

                    if (comparer.Compare(currentKey, minKey) < 0)
                    {
                        min = current;
                        minKey = currentKey;
                    }
                }

                return min;
            }
        }
    }
}
