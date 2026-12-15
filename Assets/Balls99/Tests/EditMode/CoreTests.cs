using Balls99.Core;
using NUnit.Framework;
using UnityEngine;

namespace Balls99.Tests
{
    public sealed class CoreTests
    {
        sealed class Recorder : ISimulationListener
        {
            public int hits, destroyed, pickups, landed, firstLanded;
            public void OnBlockHit(int row, int col, int hpLeft, int damage, Vector2 contact)
            {
                hits++;
                if (hpLeft == 0)
                {
                    destroyed++;
                }
            }
            public void OnPickup(int row, int col, CellKind kind) => pickups++;
            public void OnBallLanded(int ball, bool first)
            {
                landed++;
                if (first)
                {
                    firstLanded++;
                }
            }
        }

        static (BoardRules, BoardModel, BallSimulation, Recorder) Setup()
        {
            var rules = new BoardRules();
            var board = new BoardModel(rules.rows, rules.columns);
            var rec = new Recorder();
            return (rules, board, new BallSimulation(rules, board, rec), rec);
        }

        static void Run(BallSimulation sim, Vector2 dir, float seconds = 30f)
        {
            const float dt = 1f / 60f;
            float launchTimer = 0f;
            for (float elapsed = 0f; elapsed < seconds && !sim.IsTurnComplete; elapsed += dt)
            {
                launchTimer += dt;
                while (!sim.AllLaunched && launchTimer >= 0.07f)
                {
                    launchTimer -= 0.07f;
                    sim.LaunchNext(dir);
                }
                sim.Step(dt);
            }
        }

        [Test]
        public void StraightShotHitsBlockAndReturns()
        {
            var (rules, board, sim, rec) = Setup();
            board[5, rules.columns / 2] = Cell.Block(3);
            sim.Reset(1, 0f);
            Run(sim, Vector2.up);
            Assert.IsTrue(sim.IsTurnComplete);
            Assert.AreEqual(1, rec.hits, "a vertical ball should hit the centred block once and bounce straight back");
            Assert.AreEqual(2, board[5, rules.columns / 2].hp);
            Assert.AreEqual(0f, sim.GatherX, 1e-3f);
        }

        [Test]
        public void ManyBallsDestroyBlockAndAllLand()
        {
            var (rules, board, sim, rec) = Setup();
            board[4, 3] = Cell.Block(5);
            sim.Reset(20, 0f);
            Run(sim, Vector2.up);
            Assert.IsTrue(sim.IsTurnComplete);
            Assert.AreEqual(CellKind.Empty, board[4, 3].kind);
            Assert.AreEqual(1, rec.destroyed);
            Assert.AreEqual(20, rec.landed);
            Assert.AreEqual(1, rec.firstLanded);
        }

        [Test]
        public void ShallowAngleStillReturns()
        {
            var (rules, board, sim, _) = Setup();
            sim.Reset(3, 0f);
            Run(sim, rules.AimDirection(rules.maxAimAngle), 60f);
            Assert.IsTrue(sim.IsTurnComplete, "min vertical speed must stop balls skating sideways forever");
        }

        [Test]
        public void BallsNeverLeaveTheBoard()
        {
            var (rules, board, sim, _) = Setup();
            var gen = new RowGenerator(new RowRules(), 7);
            var row = new Cell[rules.columns];
            for (int index = 0; index < 6; index++)
            {
                gen.Generate(10, row);
                board.SetRow(index, row);
            }
            sim.Reset(50, 1.3f);
            const float dt = 1f / 30f;
            float timer = 0f;
            var dir = rules.AimDirection(-33f);
            for (int index = 0; index < 3000 && !sim.IsTurnComplete; index++)
            {
                timer += dt;
                while (!sim.AllLaunched && timer >= 0.07f)
                {
                    timer -= 0.07f;
                    sim.LaunchNext(dir);
                }
                sim.Step(dt * 3f); // worst case: 3x fast-forward at 30 fps
                for (int simIndex = 0; simIndex < sim.Count; simIndex++)
                {
                    var position = sim.GetPosition(simIndex);
                    Assert.LessOrEqual(Mathf.Abs(position.x), rules.HalfWidth - rules.ballRadius + 1e-3f);
                    Assert.LessOrEqual(position.y, rules.TopZ - rules.ballRadius + 1e-3f);
                    Assert.GreaterOrEqual(position.y, rules.LaunchZ - 1e-3f);
                }
            }
            Assert.IsTrue(sim.IsTurnComplete);
        }

        [Test]
        public void RecallEndsTurn()
        {
            var (rules, board, sim, _) = Setup();
            sim.Reset(30, 0f);
            for (int index = 0; index < 5; index++)
            {
                sim.LaunchNext(rules.AimDirection(20f));
            }

            sim.Step(0.3f);
            sim.RecallAll();
            for (int index = 0; index < 300 && !sim.IsTurnComplete; index++)
            {
                sim.Step(1f / 60f);
            }

            Assert.IsTrue(sim.IsTurnComplete);
        }

        [Test]
        public void PickupIsCollected()
        {
            var (rules, board, sim, rec) = Setup();
            board[6, 3] = Cell.Of(CellKind.BallPickup);
            sim.Reset(1, 0f);
            Run(sim, Vector2.up);
            Assert.AreEqual(1, rec.pickups);
            Assert.AreEqual(CellKind.Empty, board[6, 3].kind);
        }

        [Test]
        public void RowGeneratorAlwaysHasOnePickupAndAtLeastOneBlock()
        {
            var gen = new RowGenerator(new RowRules(), 42);
            var row = new Cell[7];
            for (int level = 1; level < 300; level++)
            {
                gen.Generate(level, row);
                int pickups = 0, blocks = 0;
                foreach (var cell in row)
                {
                    if (cell.kind == CellKind.BallPickup)
                    {
                        pickups++;
                    }

                    if (cell.kind == CellKind.Block)
                    {
                        blocks++;
                        Assert.IsTrue(cell.hp == level || cell.hp == level * 2);
                    }
                }
                Assert.AreEqual(1, pickups);
                Assert.GreaterOrEqual(blocks, 1);
                Assert.LessOrEqual(blocks, 6);
            }
        }

        [Test]
        public void ShiftMovesRowsAndCollectsBottomPickups()
        {
            var board = new BoardModel(4, 3);
            board[0, 1] = Cell.Block(2);
            board[3, 0] = Cell.Of(CellKind.BallPickup);
            var result = board.ShiftDown();
            Assert.AreEqual(1, result.ballsCollected);
            Assert.AreEqual(CellKind.Block, board[1, 1].kind);
            Assert.AreEqual(CellKind.Empty, board[0, 1].kind);
            Assert.IsFalse(board.WillCrossLine);
            board.ShiftDown();
            board.ShiftDown();
            Assert.IsTrue(board.WillCrossLine);
        }

        [Test]
        public void DoubleDamageVolleyBreaksBlocksFaster()
        {
            var (rules, board, sim, rec) = Setup();
            board[5, rules.columns / 2] = Cell.Block(3);
            sim.HitDamage = 2;
            sim.Reset(1, 0f);
            Run(sim, Vector2.up);
            Assert.AreEqual(1, board[5, rules.columns / 2].hp, "one on-beat hit removes two hp");
            sim.Reset(1, 0f);
            Run(sim, Vector2.up);
            Assert.AreEqual(CellKind.Empty, board[5, rules.columns / 2].kind, "damage is capped at the hp left");
            Assert.AreEqual(1, rec.destroyed);
        }

        [Test]
        public void BeatJudgementWindows()
        {
            Assert.AreEqual(Balls99.Runtime.BeatJudgement.Perfect, Balls99.Runtime.BeatClock.Judge(0f));
            Assert.AreEqual(Balls99.Runtime.BeatJudgement.Perfect, Balls99.Runtime.BeatClock.Judge(-0.07f));
            Assert.AreEqual(Balls99.Runtime.BeatJudgement.Good, Balls99.Runtime.BeatClock.Judge(0.12f));
            Assert.AreEqual(Balls99.Runtime.BeatJudgement.Miss, Balls99.Runtime.BeatClock.Judge(0.2f));
            Assert.AreEqual(Balls99.Runtime.BeatJudgement.Miss, Balls99.Runtime.BeatClock.Judge(-0.29f));
        }

        [Test]
        public void CalibrationUsesMedianAndClamps()
        {
            var taps = new System.Collections.Generic.List<float> { 0.04f, 0.05f, 0.06f, 0.05f, 0.30f, 0.05f, 0.045f, 0.055f };
            Assert.AreEqual(0.05, Balls99.Runtime.BeatClock.CalibrationFromTaps(taps), 0.002, "one stray tap must not skew the offset");
            Assert.AreEqual(-0.25, Balls99.Runtime.BeatClock.CalibrationFromTaps(new[] { -0.4f, -0.4f, -0.4f }), 1e-6);
            Assert.AreEqual(0.0, Balls99.Runtime.BeatClock.CalibrationFromTaps(new float[0]), 1e-6);
        }

        [Test]
        public void DailySeedIsStableAndChangesDaily()
        {
            int firstSeed = Balls99.Runtime.DailySeed.For(new System.DateTime(2026, 10, 25));
            Assert.AreEqual(firstSeed, Balls99.Runtime.DailySeed.For(new System.DateTime(2026, 10, 25, 23, 59, 0)));
            Assert.AreNotEqual(firstSeed, Balls99.Runtime.DailySeed.For(new System.DateTime(2026, 10, 26)));
            var genA = new RowGenerator(new RowRules(), firstSeed);
            var genB = new RowGenerator(new RowRules(), firstSeed);
            var rowA = new Cell[7];
            var rowB = new Cell[7];
            for (int level = 1; level < 40; level++)
            {
                genA.Generate(level, rowA);
                genB.Generate(level, rowB);
                for (int index = 0; index < 7; index++)
                {
                    Assert.AreEqual(rowA[index].kind, rowB[index].kind);
                    Assert.AreEqual(rowA[index].hp, rowB[index].hp);
                }
            }
        }

        [Test]
        public void CastBallStopsAtBlockAndWall()
        {
            var (rules, board, sim, _) = Setup();
            var cellCenter = rules.CellCenter(5, 3);
            board[5, 3] = Cell.Block(1);
            float distance = sim.CastBall(Vector2.zero, Vector2.up, 100f, out var hitNormal);
            Assert.AreEqual(cellCenter.y - rules.blockRadius - rules.ballRadius, distance, 1e-3f);
            Assert.AreEqual(Vector2.down, hitNormal);
            float width = sim.CastBall(Vector2.zero, Vector2.right, 100f, out hitNormal);
            Assert.AreEqual(rules.HalfWidth - rules.ballRadius, width, 1e-3f);
        }
    }
}
