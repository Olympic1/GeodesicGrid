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
        private readonly BitArray set;

        /// <summary>
        /// Creates an empty set for the cells at the given level.
        /// </summary>
        public CellSet(int level)
        {
            set = new BitArray((int)Cell.CountAtLevel(level));
        }

        /// <summary>
        /// Restores a set that was saved with <see cref="ToByteArray"/>.
        /// </summary>
        /// <param name="level">The level of the set that was saved.</param>
        /// <param name="array">The saved bytes.</param>
        public CellSet(int level, byte[] array)
        {
            set = new BitArray(array);

            // The bytes contain a few bits too many, because the number of cells is not a multiple of eight.
            set.Length = (int)Cell.CountAtLevel(level);
        }

        /// <summary>
        /// Whether a cell is in the set. Set it to true to add the cell, or to false to remove it.
        /// </summary>
        /// <exception cref="ArgumentException">The cell does not exist yet at the level of this set.</exception>
        public bool this[Cell cell]
        {
            get
            {
                if (cell.Index >= set.Count)
                {
                    throw new ArgumentException();
                }

                return set[(int)cell.Index];
            }
            set
            {
                if (cell.Index >= set.Count)
                {
                    throw new ArgumentException();
                }

                set[(int)cell.Index] = value;
            }
        }

        /// <summary>
        /// Enumerates only the cells that are in the set, in the order of their number.
        /// </summary>
        public IEnumerator<Cell> GetEnumerator()
        {
            for (var i = 0; i < set.Count; i++)
            {
                if (set[i])
                {
                    yield return new Cell((uint)i);
                }
            }
        }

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
            byte[] ret = new byte[(set.Length - 1) / 8 + 1];
            set.CopyTo(ret, 0);
            return ret;
        }
    }
}
