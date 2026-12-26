using System.Linq;
using NUnit.Framework;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// Checks the classes that store something per cell or per triangle: <see cref="CellMap{T}"/>,
    /// <see cref="CellSet"/> and <see cref="BoundsMap"/>.
    /// </summary>
    [TestFixture]
    public class StorageTests
    {
        [Test]
        public void CellMap_KeepsOneValuePerCell([Range(0, 4)] int level)
        {
            CellMap<uint> map = new(level, cell => cell.Index * 2);

            Assert.That(map.Level, Is.EqualTo(level));
            Assert.That(map.Select(pair => pair.Key), Is.EqualTo(Cell.AtLevel(level)));
            Assert.That(map.All(pair => pair.Value == pair.Key.Index * 2));
        }

        [Test]
        public void CellMap_CopyIsIndependent()
        {
            CellMap<int> original = new(1);
            CellMap<int> copy = new(original)
            {
                [new Cell(5)] = 7
            };

            Assert.That(copy[new Cell(5)], Is.EqualTo(7));
            Assert.That(original[new Cell(5)], Is.EqualTo(0));
        }

        [Test]
        public void CellMap_ThrowsIfTheCellDoesNotExistYet()
        {
            CellMap<int> map = new(0);

            Assert.That(() => map[new Cell(12)], Throws.ArgumentException);
            Assert.That(() => map[new Cell(12)] = 1, Throws.ArgumentException);
        }

        /// <summary>
        /// Kethane saves the scanned cells this way. The bytes must not change, or old saved games become unreadable.
        /// </summary>
        [Test]
        public void CellSet_SavesInAFixedFormat()
        {
            CellSet set = new(0)
            {
                [new Cell(0)] = true,
                [new Cell(3)] = true,
                [new Cell(11)] = true
            };

            Assert.That(set.ToByteArray(), Is.EqualTo(new byte[] { 0b0000_1001, 0b0000_1000 }));
        }

        [Test]
        public void CellSet_SurvivesSavingAndLoading([Range(0, 4)] int level)
        {
            CellSet set = new(level);

            foreach (Cell cell in Cell.AtLevel(level).Where(c => c.Index % 3 == 0))
            {
                set[cell] = true;
            }

            CellSet loaded = new(level, set.ToByteArray());

            Assert.That(loaded, Is.EqualTo(Cell.AtLevel(level).Where(c => c.Index % 3 == 0)));
        }

        [Test]
        public void CellSet_ThrowsIfTheCellDoesNotExistYet()
        {
            CellSet set = new(0);

            Assert.That(() => set[new Cell(12)], Throws.ArgumentException);
            Assert.That(() => set[new Cell(12)] = true, Throws.ArgumentException);
        }

        /// <summary>
        /// A raycast skips a large triangle if the ray stays above its highest point. So every smaller triangle in it
        /// has to stay between its lowest and highest point, or the raycast skips too much.
        /// </summary>
        [Test]
        public void BoundsMap_ContainsAllSmallerTriangles()
        {
            const int finest = 4;
            CellMap<float> heights = TestData.BumpyHeights(1, finest);
            BoundsMap bounds = new(cell => heights[cell], finest);

            for (int level = 0; level < finest; level++)
            {
                foreach (Triangle triangle in Triangle.AtLevel(level))
                {
                    foreach (Triangle child in triangle.GetChildren(level + 1))
                    {
                        Assert.That(bounds.GetMin(child, level + 1), Is.GreaterThanOrEqualTo(bounds.GetMin(triangle, level)));
                        Assert.That(bounds.GetMax(child, level + 1), Is.LessThanOrEqualTo(bounds.GetMax(triangle, level)));
                    }
                }
            }
        }
    }
}