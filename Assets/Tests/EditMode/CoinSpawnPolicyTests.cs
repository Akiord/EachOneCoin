using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace EachOneCoin.Tests
{
    public class CoinSpawnPolicyTests
    {
        private static readonly GridPosition Origin = new GridPosition(6, 9);
        private static GridPosition At(int x, int y) => new GridPosition(Origin.X + x, Origin.Y + y);

        private static List<GridPosition> Select(int count, int rotation, Func<GridPosition, bool> safe)
        {
            var candidates = new List<GridPosition>();
            for (int radius = 2; radius <= 5; radius++)
                CoinSpawnPolicy.AddSafeRing(Origin, radius, rotation, safe, candidates);
            var selected = new List<GridPosition>();
            CoinSpawnPolicy.SelectDispersedCells(Origin, count, rotation, candidates, selected);
            return selected;
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void OpenMine_EachDeliveryIsCentredAndFourTurnsTreatAllDirectionsEqually(int count)
        {
            var cycle = new List<GridPosition>();
            for (int turn = 0; turn < 4; turn++)
            {
                var cells = Select(count, turn, _ => true);
                Assert.That(cells.Count, Is.EqualTo(count));
                Assert.That(cells, Is.Unique);
                Assert.That(cells.Sum(c => c.X - Origin.X), Is.Zero);
                Assert.That(cells.Sum(c => c.Y - Origin.Y), Is.Zero);
                Assert.That(cells.All(c => Math.Abs(c.X - Origin.X) + Math.Abs(c.Y - Origin.Y) == 2), Is.True);
                cycle.AddRange(cells);
            }
            var rotated = cycle.Select(c => At(c.Y - Origin.Y, Origin.X - c.X));
            CollectionAssert.AreEquivalent(cycle, rotated);
            if (count == 4) Assert.That(cycle.Distinct().Count(), Is.EqualTo(8));
        }

        [Test]
        public void BlockedTemplate_RotatesBeforeUsingIrregularOrDistantCells()
        {
            var cells = Select(3, 0, p => !p.Equals(At(0, 2)));
            CollectionAssert.AreEquivalent(new[] { At(2, 0), At(-1, 1), At(-1, -1) }, cells);
        }

        [Test]
        public void EveryInnerRingObstruction_FillsFromSafeCellsWithoutDuplicates()
        {
            var ring = new List<GridPosition>();
            CoinSpawnPolicy.AddSafeRing(Origin, 2, 0, _ => true, ring);
            Assert.That(ring.Count, Is.EqualTo(8));
            Assert.That(ring, Is.Unique);
            var selected = new List<GridPosition>();
            for (int mask = 0; mask < 256; mask++)
            {
                var safe = ring.Where((cell, index) => (mask & (1 << index)) != 0).ToList();
                for (int count = 2; count <= 4; count++)
                {
                    CoinSpawnPolicy.SelectDispersedCells(Origin, count, 0, safe, selected);
                    Assert.That(selected.Count, Is.EqualTo(Math.Min(safe.Count, count)), $"mask={mask}");
                    Assert.That(selected, Is.Unique);
                    CollectionAssert.IsSubsetOf(selected, safe);
                }
            }
        }

        [Test]
        public void SparseMine_RetriesFirstChoiceBeforeAllowingAdjacentCells()
        {
            var safe = new[] { At(0, 2), At(1, 2), At(-1, 2) };
            CollectionAssert.AreEquivalent(new[] { At(1, 2), At(-1, 2) }, Select(2, 0, p => safe.Contains(p)));
        }

        [Test]
        public void SparseMine_PrefersSpacingThenAllowsAdjacentCellsWhenNecessary()
        {
            var safe = new[] { At(0, 2), At(0, 3), At(0, -5) };
            var pair = Select(2, 0, p => safe.Contains(p));
            CollectionAssert.AreEquivalent(new[] { At(0, 2), At(0, -5) }, pair);
            CollectionAssert.AreEquivalent(safe, Select(4, 0, p => safe.Contains(p)));
            Assert.That(Select(2, 0, _ => false), Is.Empty);
        }
    }
}
