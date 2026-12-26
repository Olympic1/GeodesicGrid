namespace GeodesicGrid
{
    /// <summary>
    /// Fast calculations with whole numbers, for the numbering of the cells.
    /// </summary>
    internal static class IntMath
    {
        /// <summary>
        /// Calculates x to the power of pow.
        /// </summary>
        /// <remarks>
        /// Instead of multiplying by x again and again, this squares x at every step: x, x^2, x^4, x^8, ...
        /// and multiplies only those that are needed. For example x^5 = x^4 * x, because 5 is 101 in binary.
        /// </remarks>
        // From: http://stackoverflow.com/a/383596/303422
        public static int Pow(int x, uint pow)
        {
            int ret = 1;

            while (pow != 0)
            {
                if ((pow & 1) == 1)
                {
                    ret *= x;
                }

                x *= x;
                pow >>= 1;
            }

            return ret;
        }

        /// <summary>
        /// A lookup table for <see cref="LogBase2"/>: the answer for each of the 32 possible results of the multiplication there.
        /// </summary>
        private static readonly int[] MultiplyDeBruijnBitPosition =
        [
            0, 9, 1, 10, 13, 21, 2, 29, 11, 14, 16, 18, 22, 25, 3, 30,
            8, 12, 20, 28, 15, 17, 24, 7, 19, 27, 23, 6, 26, 5, 4, 31
        ];

        /// <summary>
        /// Calculates the base 2 logarithm, rounded down: the position of the highest 1 in the binary number.
        /// For example 1 gives 0, 2 and 3 give 1, 4 to 7 give 2. As an exception, 0 gives 0.
        /// </summary>
        /// <remarks>
        /// A known trick, "De Bruijn multiplication", that needs no loop and no floating point numbers.
        /// </remarks>
        public static int LogBase2(uint v)
        {
            // Turn everything after the highest 1 into ones as well: 00010100 becomes 00011111.
            v |= v >> 1;
            v |= v >> 2;
            v |= v >> 4;
            v |= v >> 8;
            v |= v >> 16;

            // Now only 32 different numbers are possible, besides 0. This special constant is chosen so that the
            // highest 5 bits of the product are different for each of them: the place in the table.
            return MultiplyDeBruijnBitPosition[(v * 0x7C4ACDDU) >> 27];
        }
    }
}