using System.Collections.Generic;
using System.Linq;
using BTH.Content;
using BTH.Content.Brains;
using BTH.Content.Stages;
using BTH.Core.Combat;
using BTH.Core.Grid;
using BTH.Core.Run;
using BTH.Core.Units;
using NUnit.Framework;

namespace BTH.Core.Tests
{
    [TestFixture]
    public sealed class StageLayoutTests
    {
        [TestCase("stage-1")]
        [TestCase("stage-2")]
        [TestCase("stage-3")]
        [TestCase("stage-4")]
        [TestCase("stage-5")]
        public void Layout_HasUniqueTerrainAndSafeSeparatedSpawns(string stageId)
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage(stageId);
            var state = session.State;
            var stage = state.Stage;
            var used = new HashSet<GridCoord>();
            foreach (var terrain in stage.Terrains)
            {
                Assert.That(state.Grid.InBounds(terrain.Coord), Is.True, stageId);
                Assert.That(used.Add(terrain.Coord), Is.True, stageId + ": trùng địa hình " + terrain.Coord);
            }

            foreach (var unit in state.Units.All)
                foreach (var cell in unit.Footprint)
                    Assert.That(state.Grid.Get(cell).Terrain, Is.EqualTo(TerrainId.Floor), stageId + ": spawn " + cell);

            Assert.That(DistanceToPlayer(state.Units.Boss, state), Is.GreaterThanOrEqualTo(5));
            Assert.That(state.Telegraph.DangerCells.Contains(state.Units.Player.Position), Is.False,
                "Vị trí xuất phát phải có một nhịp tiếp cận trước khi Boss đánh trúng.");
        }

        [TestCase("stage-1")]
        [TestCase("stage-2")]
        [TestCase("stage-3")]
        [TestCase("stage-4")]
        [TestCase("stage-5")]
        public void Layout_PermanentSafeRouteReachesBossAndEveryChest(string stageId)
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage(stageId);
            var state = session.State;
            CollapseAllCrackedTiles(state);
            var reachable = SafePlayerCells(state);

            Assert.That(reachable.Any(c => state.Units.Boss.Footprint.Any(b => GridCoord.Manhattan(c, b) == 1)),
                Is.True, stageId + ": vẫn phải tiếp cận được Boss sau khi mọi cầu nứt sập.");
            foreach (var chest in state.Stage.Terrains.Where(t => t.Terrain == TerrainId.Chest))
                Assert.That(reachable.Contains(chest.Coord), Is.True, stageId + ": rương không có lối đi an toàn.");

            int exits = GridShapes.Neighbours4(state.Units.Player.Position).Count(reachable.Contains);
            Assert.That(exits, Is.GreaterThanOrEqualTo(2), stageId + ": spawn cần ít nhất hai hướng thoát.");
        }

        [TestCase("stage-1")]
        [TestCase("stage-2")]
        [TestCase("stage-3")]
        [TestCase("stage-4")]
        [TestCase("stage-5")]
        public void Layout_BossCanApproachAfterCrackedTilesCollapse_WithoutCrossingHazards(string stageId)
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage(stageId);
            var state = session.State;
            var boss = state.Units.Boss;
            CollapseAllCrackedTiles(state);
            Assert.That(session.Brains.TryGet(boss.Definition.BrainId, out var brain), Is.True);

            int steps = 0;
            while (DistanceToPlayer(boss, state) > 1 && steps++ < state.Grid.Width * state.Grid.Height)
            {
                var from = boss.Position;
                RunMovementOnly(brain.Plan(boss, state), boss, state);
                Assert.That(boss.Position, Is.Not.EqualTo(from), stageId + ": Boss bị kẹt tại " + from);
                Assert.That(GridCoord.Manhattan(from, boss.Position), Is.EqualTo(1));
                foreach (var cell in boss.Footprint)
                {
                    Assert.That(state.Grid.Get(cell).IsHazard, Is.False, stageId + ": footprint đi vào bẫy.");
                    Assert.That(state.Grid.Get(cell).BlocksMove, Is.False, stageId + ": footprint vướng tường/vực.");
                }
            }

            Assert.That(DistanceToPlayer(boss, state), Is.EqualTo(1), stageId);
        }

        [Test]
        public void BossPathfinding_DetoursWithoutOscillating_AndPlanIsRepeatable()
        {
            var state = TestWorld.State(7, 7);
            state.Units.Add(TestWorld.Unit("player", UnitFaction.Player), new GridCoord(1, 2));
            var boss = state.Units.Add(TestWorld.Boss("boss"), new GridCoord(4, 2));
            for (int y = 0; y <= 4; y++)
                state.Grid.SetTerrain(new GridCoord(3, y), TerrainId.Wall,
                    TerrainFlags.BlocksMove | TerrainFlags.BlocksLineOfSight);

            var brain = new TacticalBossBrain("test", "test", "test", 1, 1, ElementId.Physical);
            var first = brain.Plan(boss, state);
            var second = brain.Plan(boss, state);
            Assert.That(boss.Position, Is.EqualTo(new GridCoord(4, 2)), "Plan không được di chuyển unit.");
            CollectionAssert.AreEqual(first.DangerCells, second.DangerCells);
            RunMovementOnly(first, boss, state);
            Assert.That(boss.Position, Is.EqualTo(new GridCoord(4, 3)), "Phải tạm đi xa để vòng qua tường.");

            var visited = new HashSet<GridCoord> { new GridCoord(4, 2), boss.Position };
            for (int i = 0; i < 20 && DistanceToPlayer(boss, state) > 1; i++)
            {
                RunMovementOnly(brain.Plan(boss, state), boss, state);
                Assert.That(visited.Add(boss.Position), Is.True, "Boss không được lặp lại ô cũ khi đi vòng.");
            }
            Assert.That(DistanceToPlayer(boss, state), Is.EqualTo(1));
        }

        [Test]
        public void BossPathfinding_TwoByTwoChecksHazardsAcrossWholeFootprint()
        {
            var state = TestWorld.State(8, 7);
            state.Units.Add(TestWorld.Unit("player", UnitFaction.Player), new GridCoord(0, 2));
            var boss = state.Units.Add(TestWorld.Boss("large-boss", sizeX: 2, sizeY: 2), new GridCoord(4, 2));
            // Neo (3,2) trống nhưng ô phía trên của footprint sẽ đè lên dung nham (3,3).
            state.Grid.SetTerrain(new GridCoord(3, 3), TerrainId.Lava, TerrainFlags.IsHazard);
            var brain = new TacticalBossBrain("test", "test", "test", 1, 1, ElementId.Fire);

            RunMovementOnly(brain.Plan(boss, state), boss, state);
            Assert.That(boss.Position, Is.Not.EqualTo(new GridCoord(4, 2)));
            Assert.That(boss.Footprint.Contains(new GridCoord(3, 3)), Is.False);
            Assert.That(boss.Footprint.All(c => !state.Grid.Get(c).IsHazard), Is.True);
        }

        private static int DistanceToPlayer(UnitState boss, GameState state) =>
            boss.Footprint.Min(c => GridCoord.Manhattan(c, state.Units.Player.Position));

        private static void RunMovementOnly(BTH.Core.Ai.EnemyIntent intent, UnitState boss, GameState state)
        {
            var queue = new EffectQueue();
            foreach (var effect in intent.Effects)
                if (effect is StepTowardsEffect) queue.Enqueue(effect);
            queue.Run(new EffectContext(state, queue, boss.Id, boss.Position, UnitId.None,
                state.Units.Player.Position, null, 0, ElementId.None));
        }

        private static void CollapseAllCrackedTiles(GameState state)
        {
            foreach (var tile in state.Stage.Terrains.Where(t => t.Terrain == TerrainId.Cracked))
                state.Grid.SetTerrain(tile.Coord, TerrainId.Pit, TerrainFlags.BlocksMove);
        }

        private static HashSet<GridCoord> SafePlayerCells(GameState state)
        {
            var visited = new HashSet<GridCoord> { state.Units.Player.Position };
            var queue = new Queue<GridCoord>();
            queue.Enqueue(state.Units.Player.Position);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var next in GridShapes.Neighbours4(current))
                {
                    if (!state.Grid.TryGet(next, out var tile) || tile.BlocksMove || tile.IsHazard ||
                        (tile.IsOccupied && tile.Occupant != state.Units.Player.Id) || !visited.Add(next)) continue;
                    queue.Enqueue(next);
                }
            }
            return visited;
        }
    }
}
