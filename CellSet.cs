using System;
using System.Collections;
using System.Collections.Generic;

namespace GeodesicGrid
{
    /// <summary>
    /// A selection of cells: remembers for every cell whether it is in the set or not.
    /// </summary>
    /// <remarks>
    /// It uses one bit per cell, so eight cells fit in one byte.
    /// </remarks>
    public class CellSet : IEnumerable<Cell>
    {
        /// <summary>
        /// One bit per cell: 1 if the cell is in the set. The number of a cell is its place in this array.
        /// </summary>
        private readonly BitArray _set;

        /// <summary>
        /// Creates an empty set for the cells at the given level.
        /// </summary>
        public CellSet(int level)
        {
            _set = new BitArray((int)Cell.CountAtLevel(level));
        }

        /// <summary>
        /// Restores a set that was saved with <see cref="ToByteArray"/>.
        /// </summary>
        /// <param name="level">The level of the set that was saved.</param>
        /// <param name="array">The saved bytes.</param>
        public CellSet(int level, byte[] array)
        {
            _set = new BitArray(array)
            {
                // The bytes contain a few bits too many, because the number of cells is not a multiple of eight.
                Length = (int)Cell.CountAtLevel(level)
            };
        }

        /// <summary>
        /// Whether a cell is in the set. Set it to true to add the cell, or to false to remove it.
        /// </summary>
        /// <exception cref="ArgumentException">The cell does not exist yet at the level of this set.</exception>
        public bool this[Cell cell]
        {
            get
            {
                if (cell.Index >= _set.Count)
                {
                    throw new ArgumentException("The cell does not exist at the level of this set", nameof(cell));
                }

                return _set[(int)cell.Index];
            }
            set
            {
                if (cell.Index >= _set.Count)
                {
                    throw new ArgumentException("The cell does not exist at the level of this set", nameof(cell));
                }

                _set[(int)cell.Index] = value;
            }
        }

        /// <summary>
        /// Enumerates only the cells that are in the set, in the order of their number.
        /// </summary>
        public IEnumerator<Cell> GetEnumerator()
        {
            for (int i = 0; i < _set.Count; i++)
            {
                if (_set[i])
                {
                    yield return new Cell((uint)i);
                }
            }
        }

        /// <summary>
        /// The same as <see cref="GetEnumerator"/>, for old code that does not know the type of the elements.
        /// </summary>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        /// Converts the set to bytes, for example to save it. The level is not included: remember it yourself.
        /// </summary>
        public byte[] ToByteArray()
        {
            // Eight cells per byte, rounded up.
            byte[] ret = new byte[(_set.Length - 1) / 8 + 1];
            _set.CopyTo(ret, 0);
            return ret;
        }
    }
}