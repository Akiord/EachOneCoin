using System;
using System.Collections.Generic;

namespace EachOneCoin
{
    // Pure selection rules so mine rotation and coin dispersion stay testable without a running match.
    public static class CoinSpawnPolicy
    {
        private static readonly GridPosition[] Pair = { new GridPosition(0, 2), new GridPosition(0, -2) };
        private static readonly GridPosition[] Triangle = { new GridPosition(0, 2), new GridPosition(1, -1), new GridPosition(-1, -1) };
        private static readonly GridPosition[] Cross = { new GridPosition(0, 2), new GridPosition(2, 0), new GridPosition(0, -2), new GridPosition(-2, 0) };
        private static readonly GridPosition[] Corners = { new GridPosition(1, 1), new GridPosition(1, -1), new GridPosition(-1, -1), new GridPosition(-1, 1) };

        private static GridPosition RotateOffset(GridPosition origin, int x, int y, int quarterTurns)
        {
            switch (quarterTurns & 3)
            {
                case 1: return new GridPosition(origin.X + y, origin.Y - x);
                case 2: return new GridPosition(origin.X - x, origin.Y - y);
                case 3: return new GridPosition(origin.X - y, origin.Y + x);
                default: return new GridPosition(origin.X + x, origin.Y + y);
            }
        }

        // Visit each cell of the Manhattan ring once. Rotating the starting point also
        // rotates tie breaks when an obstruction rules out every regular pattern.
        public static void AddSafeRing(GridPosition origin, int radius, int rotation, Func<GridPosition, bool> isSafe, List<GridPosition> candidates)
        {
            for (int side = 0; side < 4; side++)
                for (int step = 0; step < radius; step++)
                {
                    var cell = RotateOffset(origin, step, radius - step, rotation + side);
                    if (isSafe(cell)) candidates.Add(cell);
                }
        }

        private static bool TrySelectPattern(GridPosition origin, int count, int rotation, List<GridPosition> candidates, List<GridPosition> selected)
        {
            for (int turn = 0; turn < (count == 3 ? 4 : 2); turn++)
            {
                int direction = rotation + turn;
                // A quarter turn leaves a cross unchanged. Alternate the two balanced four-cell sets.
                GridPosition[] pattern;
                if (count == 2) pattern = Pair;
                else if (count == 3) pattern = Triangle;
                else pattern = (direction & 1) == 0 ? Cross : Corners;
                selected.Clear();
                foreach (var offset in pattern)
                {
                    var cell = RotateOffset(origin, offset.X, offset.Y, direction);
                    if (!candidates.Contains(cell)) break;
                    selected.Add(cell);
                }
                if (selected.Count == count) return true;
            }
            selected.Clear();
            return false;
        }

        // Candidates are ordered by increasing radius. Within a ring prefer the cell
        // farthest from the nearest selected coin, relaxing spacing only as a last resort.
        public static void SelectDispersedCells(GridPosition origin, int count, int rotation, List<GridPosition> candidates, List<GridPosition> selected)
        {
            if (count < 2 || count > 4) throw new ArgumentOutOfRangeException(nameof(count));
            if (TrySelectPattern(origin, count, rotation, candidates, selected)) return;
            while (selected.Count < count)
            {
                int best = -1, bestDistance = 1, bestRadius = int.MaxValue;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var cell = candidates[i];
                    int radius = Distance(origin, cell);
                    if (radius > bestRadius) break;
                    int nearest = int.MaxValue;
                    foreach (var other in selected) nearest = Math.Min(nearest, Distance(cell, other));
                    if (nearest <= bestDistance) continue;
                    best = i;
                    bestRadius = radius;
                    bestDistance = nearest;
                }
                if (best < 0) break;
                selected.Add(candidates[best]);
            }
            if (selected.Count == count) return;
            // A greedy first choice can block two otherwise compatible cells. Only
            // retry a constrained ring, and never recurse beyond four coins.
            int target = Math.Min(count, candidates.Count);
            if (selected.Count == target) return;
            selected.Clear();
            if (!TryFillSeparated(candidates, 0, selected, target))
                FillAdditionalCells(candidates, selected, target, 2);
        }

        private static bool TryFillSeparated(List<GridPosition> candidates, int start, List<GridPosition> selected, int target)
        {
            if (selected.Count == target) return true;
            int last = candidates.Count - (target - selected.Count);
            for (int i = start; i <= last; i++)
            {
                bool separated = true;
                foreach (var other in selected)
                    if (!IsApart(other, candidates[i], 2)) { separated = false; break; }
                if (!separated) continue;
                selected.Add(candidates[i]);
                if (TryFillSeparated(candidates, i + 1, selected, target)) return true;
                selected.RemoveAt(selected.Count - 1);
            }
            return false;
        }

        private static int Distance(GridPosition a, GridPosition b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        // A roll in [0, CandidateCount) picks a mine while never repeating the previous index.
        public static int CandidateCount(int mineCount, int previous)
        {
            if (mineCount <= 0) throw new ArgumentOutOfRangeException(nameof(mineCount));
            return mineCount == 1 || previous < 0 || previous >= mineCount ? mineCount : mineCount - 1;
        }

        public static int SelectMine(int mineCount, int previous, int roll)
        {
            int candidates = CandidateCount(mineCount, previous);
            if (roll < 0 || roll >= candidates) throw new ArgumentOutOfRangeException(nameof(roll));
            return candidates == mineCount || roll < previous ? roll : roll + 1;
        }

        // Preferred spread: separated cells that also sit in different quadrants around the mine.
        public static bool AreDispersed(GridPosition origin, GridPosition first, GridPosition second, int minimumDistance)
            => IsApart(first, second, minimumDistance) && Quadrant(origin, first) != Quadrant(origin, second);

        // Fallback spread: distinct cells that are not direct neighbours.
        public static bool IsApart(GridPosition first, GridPosition second, int minimumDistance)
            => !first.Equals(second) && Distance(first, second) >= minimumDistance;

        // Adds distinct candidates, preferring cells separated from every existing selection.
        // If necessary, adjacent safe cells are used rather than silently discarding a delivery.
        public static void FillAdditionalCells(IReadOnlyList<GridPosition> candidates, List<GridPosition> selected, int targetCount, int minimumDistance)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (selected == null) throw new ArgumentNullException(nameof(selected));
            if (targetCount < 1 || targetCount > 4) throw new ArgumentOutOfRangeException(nameof(targetCount));
            for (int pass = 0; pass < 2 && selected.Count < targetCount; pass++)
            {
                for (int i = 0; i < candidates.Count && selected.Count < targetCount; i++)
                {
                    var candidate = candidates[i];
                    bool valid = true;
                    for (int j = 0; j < selected.Count; j++)
                    {
                        if (candidate.Equals(selected[j]) || (pass == 0 && !IsApart(candidate, selected[j], minimumDistance)))
                        {
                            valid = false;
                            break;
                        }
                    }
                    if (valid) selected.Add(candidate);
                }
            }
        }

        private static int Quadrant(GridPosition origin, GridPosition cell)
            => ((Math.Sign(cell.X - origin.X) + 1) * 3) + Math.Sign(cell.Y - origin.Y) + 1;
    }
}
