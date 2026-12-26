using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// Checks the cells: how many there are, where they lie, who their neighbors are, and finding one at a direction.
    /// </summary>
    [TestFixture]
    public class CellTests
    {
        [TestCase(0, 12u)]
        [TestCase(1, 42u)]
        [TestCase(2, 162u)]
        [TestCase(5, 10242u)]
        public void CountAtLevel_IsKnownNumber(int level, uint expected)
        {
            Assert.That(Cell.CountAtLevel(level), Is.EqualTo(expected));
            Assert.That(Cell.AtLevel(level).Count(), Is.EqualTo((int)expected));
        }

        /// <summary>
        /// Saved games store the number of a cell. If a number ever means another place, all deposits and scans move.
        /// The values come from the library as it was before the clean-up of December 2026.
        /// </summary>
        [TestCase(0u, 0f, 1f, 0f)]
        [TestCase(1u, 0f, -1f, 0f)]
        [TestCase(2u, 0.276393f, 0.447214f, 0.850651f)]
        [TestCase(3u, -0.276393f, -0.447214f, 0.850651f)]
        [TestCase(10u, 0.894427f, 0.447214f, 0f)]
        [TestCase(11u, 0.723607f, -0.447214f, 0.525731f)]
        [TestCase(12u, 0f, 0f, 1f)]
        [TestCase(13u, -0.262866f, 0.525731f, 0.809017f)]
        [TestCase(41u, 0.587785f, 0f, 0.809017f)]
        [TestCase(42u, 0.143665f, 0.232454f, 0.961938f)]
        [TestCase(100u, -0.361803f, -0.894427f, -0.262866f)]
        [TestCase(161u, 0.449186f, 0.232454f, 0.862669f)]
        [TestCase(1000u, 0.569813f, -0.494578f, -0.656282f)]
        [TestCase(5000u, -0.055615f, -0.216717f, -0.974649f)]
        [TestCase(10241u, 0.299433f, 0.421915f, 0.855762f)]
        public void Position_NeverChanges(uint index, float x, float y, float z)
        {
            Assert.That((new Cell(index).Position - new Vector3(x, y, z)).magnitude, Is.LessThan(1e-5f));
        }

        [Test]
        public void Position_IsOnSphereWithRadiusOne()
        {
            foreach (Cell cell in Cell.AtLevel(4))
            {
                Assert.That(cell.Position.magnitude, Is.EqualTo(1).Within(1e-5), $"Cell {cell.Index}");
            }
        }

        [Test]
        public void Position_IsTheSameAfterClearCache()
        {
            Vector3[] before = [.. Cell.AtLevel(3).Select(c => c.Position)];

            Cell.ClearCache();

            Assert.That(Cell.AtLevel(3).Select(c => c.Position), Is.EqualTo(before));
        }

        /// <summary>
        /// A sphere always has exactly 12 pentagons. All other cells are hexagons.
        /// </summary>
        [Test]
        public void GetNeighbors_GivesFiveForPentagonsAndSixForTheRest([Range(0, 4)] int level)
        {
            foreach (Cell cell in Cell.AtLevel(level))
            {
                Cell[] neighbors = [.. cell.GetNeighbors(level)];

                Assert.That(neighbors, Has.Length.EqualTo(cell.IsPentagon ? 5 : 6), $"Cell {cell.Index}");
                Assert.That(neighbors, Is.Unique, $"Cell {cell.Index}");
                Assert.That(neighbors, Does.Not.Contain(cell), $"Cell {cell.Index}");
            }

            Assert.That(Cell.AtLevel(level).Count(c => c.IsPentagon), Is.EqualTo(12));
        }

        /// <summary>
        /// Two cells are neighbors exactly when a triangle connects them. This finds them in another way than
        /// <see cref="Cell.GetNeighbors(int)"/> does, and so also proves that being neighbors works both ways.
        /// </summary>
        [Test]
        public void GetNeighbors_AgreesWithTheTriangles([Range(0, 4)] int level)
        {
            Dictionary<Cell, HashSet<Cell>> connected = Cell.AtLevel(level).ToDictionary(c => c, c => new HashSet<Cell>());

            foreach (Triangle triangle in Triangle.AtLevel(level))
            {
                Cell[] corners = [.. triangle.GetVertices(level)];

                foreach (Cell corner in corners)
                {
                    connected[corner].UnionWith(corners.Where(c => c != corner));
                }
            }

            foreach (Cell cell in Cell.AtLevel(level))
            {
                Assert.That(cell.GetNeighbors(level), Is.EquivalentTo(connected[cell]), $"Cell {cell.Index}");
            }
        }

        [Test]
        public void GetNeighbors_ThrowsIfTheCellDoesNotExistYet()
        {
            Assert.That(() => new Cell(12).GetNeighbors(0).ToArray(), Throws.ArgumentException);
        }

        /// <summary>
        /// The outline of a cell has a corner between every two neighbors.
        /// </summary>
        [Test]
        public void GetVertices_GivesOneCornerPerNeighbor([Range(0, 3)] int level)
        {
            foreach (Cell cell in Cell.AtLevel(level))
            {
                Assert.That(cell.GetVertices(level).Count(), Is.EqualTo(cell.IsPentagon ? 5 : 6), $"Cell {cell.Index}");
            }
        }

        /// <summary>
        /// Compares with the slow but certain way: measure the distance to every cell of the grid.
        /// Before the bugfix, about 1 in 25 directions gave a neighbor of the right cell.
        /// </summary>
        [Test]
        public void Containing_FindsTheNearestCell([Range(0, 5)] int level)
        {
            Vector3[] positions = [.. Cell.AtLevel(level).Select(c => c.Position)];

            foreach (Vector3 direction in TestData.Directions(1000, seed: 1))
            {
                Cell found = Cell.Containing(direction, level);
                float best = positions.Max(p => Vector3.Dot(p, direction));

                // Exactly on a border, rounding decides which cell it is. So compare how close it is, not the number.
                Assert.That(Vector3.Dot(found.Position, direction), Is.EqualTo(best).Within(1e-6), $"Direction {direction:F4}");
                Assert.That(found.Contains(direction, level), $"Direction {direction:F4}");
            }
        }

        [Test]
        public void Containing_FindsEveryCellAtItsOwnCenter([Range(0, 4)] int level)
        {
            foreach (Cell cell in Cell.AtLevel(level))
            {
                // The length of the direction must not matter: 600 km is the radius of Kerbin.
                Assert.That(Cell.Containing(cell.Position * 600000, level), Is.EqualTo(cell));
            }
        }

        [Test]
        public void GetParent_GivesACellOfACoarserLevel()
        {
            foreach (Cell cell in Cell.AtLevel(4).Where(c => !c.IsPentagon))
            {
                Cell parent = cell.GetParent();

                Assert.That(parent.Level, Is.LessThan(cell.Level), $"Cell {cell.Index}");
                Assert.That(parent.GetNeighbors(cell.Level), Does.Contain(cell), $"Cell {cell.Index}");
            }
        }

        [Test]
        public void GetParent_ThrowsForTheFirstTwelveCells()
        {
            Assert.That(() => new Cell(11).GetParent(), Throws.InvalidOperationException);
        }
    }
}