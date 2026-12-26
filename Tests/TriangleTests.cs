using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// Checks the triangles: how many there are, their corners, and how large ones are divided into smaller ones.
    /// </summary>
    [TestFixture]
    public class TriangleTests
    {
        [TestCase(0, 20u)]
        [TestCase(1, 80u)]
        [TestCase(5, 20480u)]
        public void CountAtLevel_IsKnownNumber(int level, uint expected)
        {
            Assert.That(Triangle.CountAtLevel(level), Is.EqualTo(expected));
            Assert.That(Triangle.AtLevel(level).Count(), Is.EqualTo((int)expected));
        }

        /// <summary>
        /// Unity only draws a triangle whose corners are clockwise, seen from the outside.
        /// </summary>
        [Test]
        public void GetVertices_IsClockwiseFromTheOutside([Range(0, 4)] int level)
        {
            foreach (Triangle triangle in Triangle.AtLevel(level))
            {
                Vector3[] corners = [.. triangle.GetVertices(level).Select(c => c.Position)];
                Vector3 normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]);

                Assert.That(corners, Has.Length.EqualTo(3));
                Assert.That(Vector3.Dot(normal, corners[0]), Is.GreaterThan(0), $"Triangle {triangle.Index}");
            }
        }

        [Test]
        public void GetChildren_GivesEverySmallerTriangleOnce([Range(0, 4)] int level)
        {
            IEnumerable<uint> children = Triangle.AtLevel(level).SelectMany(t => t.GetChildren(level + 1)).Select(t => t.Index);

            Assert.That(children, Is.EquivalentTo(Triangle.AtLevel(level + 1).Select(t => t.Index)));
        }

        /// <summary>
        /// Before the bugfix, 1 in 4 triangles got the wrong parent.
        /// </summary>
        [Test]
        public void GetParent_IsTheReverseOfGetChildren([Range(0, 4)] int level)
        {
            foreach (Triangle parent in Triangle.AtLevel(level))
            {
                foreach (Triangle child in parent.GetChildren(level + 1))
                {
                    Assert.That(child.GetParent(level).Index, Is.EqualTo(parent.Index), $"Child {child.Index}");
                }
            }
        }

        [Test]
        public void GetParent_CanSkipLevels()
        {
            foreach (Triangle top in Triangle.AtLevel(0))
            {
                IEnumerable<Triangle> parts = [top];

                for (int level = 1; level <= 4; level++)
                {
                    int current = level;
                    parts = [.. parts.SelectMany(t => t.GetChildren(current))];
                }

                Assert.That(parts.Select(t => t.GetParent(0).Index), Is.All.EqualTo(top.Index));
            }
        }

        [Test]
        public void GetVertices_ThrowsIfTheTriangleDoesNotExistYet()
        {
            Assert.That(() => Triangle.AtLevel(2).Last().GetVertices(0).ToArray(), Throws.ArgumentException);
        }

        [Test]
        public void GetChildren_ThrowsIfTheLevelIsTooLow()
        {
            Assert.That(() => Triangle.AtLevel(2).Last().GetChildren(0).ToArray(), Throws.ArgumentException);
        }
    }
}