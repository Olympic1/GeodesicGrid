using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace GeodesicGrid
{
    /// <summary>
    /// Stores one value for every cell of the grid, for example a height or a color.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <remarks>
    /// It works like a dictionary with cells as keys, but it is really an array:
    /// the number of a cell is its place in the array. That is smaller and faster.
    /// </remarks>
    public class CellMap<T> : IEnumerable<KeyValuePair<Cell, T>>
    {
        /// <summary>
        /// The values. The number of a cell is its place in this array.
        /// </summary>
        private readonly T[] _values;

        /// <summary>
        /// Creates a map for all cells at the given level, with empty (default) values.
        /// </summary>
        public CellMap(int level)
        {
            _values = new T[Cell.CountAtLevel(level)];
        }

        /// <summary>
        /// Creates a map for all cells at the given level, and calculates the value of each.
        /// </summary>
        /// <param name="level">The level of the grid.</param>
        /// <param name="selector">Gives the value for a cell.</param>
        public CellMap(int level, Func<Cell, T> selector)
        {
            _values = [.. Cell.AtLevel(level).Select(selector)];
        }

        /// <summary>
        /// Creates a copy of another map. Changes to the copy do not change the original.
        /// </summary>
        public CellMap(CellMap<T> other)
        {
            _values = [.. other._values];
        }

        /// <summary>
        /// The level of the grid that this map was made for.
        /// </summary>
        public int Level
        {
            get
            {
                // The last cell is always one of the newest, so its level is the level of the map.
                return new Cell((uint)_values.Length - 1).Level;
            }
        }

        /// <summary>
        /// The value of a cell.
        /// </summary>
        /// <exception cref="ArgumentException">The cell does not exist yet at the level of this map.</exception>
        public T this[Cell cell]
        {
            get
            {
                if (cell.Index >= _values.Length)
                {
                    throw new ArgumentException("The cell does not exist at the level of this map", nameof(cell));
                }

                return _values[cell.Index];
            }
            set
            {
                if (cell.Index >= _values.Length)
                {
                    throw new ArgumentException("The cell does not exist at the level of this map", nameof(cell));
                }

                _values[cell.Index] = value;
            }
        }

        /// <summary>
        /// Enumerates all cells with their values, in the order of their number.
        /// </summary>
        public IEnumerator<KeyValuePair<Cell, T>> GetEnumerator()
        {
            for (uint i = 0; i < _values.Length; i++)
            {
                yield return new KeyValuePair<Cell, T>(new Cell(i), _values[i]);
            }
        }

        /// <summary>
        /// The same as <see cref="GetEnumerator"/>, for old code that does not know the type of the elements.
        /// </summary>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}