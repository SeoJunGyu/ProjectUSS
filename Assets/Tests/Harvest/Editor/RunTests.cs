using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AfterRiver.Harvest;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class RunTests
    {
        private HaulRules rules;
        private MarketRules shop;

        [SetUp]
        public void Setup()
        {
            var data = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            rules = new HaulRules(data);
            shop = new MarketRules(data, rules);
        }

        [Test]
        public void NewRunKeepsOnlyLessonAndThreeOffers()
        {
            var rivers = new HashSet<string>();
            var choices = new HashSet<string>();
            var fourth = new HashSet<int>();
            for (int seed = 1; seed <= 64; seed++)
            {
                var run = rules.StartRun(seed, false);
                CollectionAssert.AreEqual(new[] { 0, 3, 0, 3, 0, 3, 0, 3, 3, 0, 0, 0 },
                    new ArraySegment<int>(run.souls, 0, 12));
                CollectionAssert.AreEqual(run.souls, rules.StartRun(seed, true).souls);
                rivers.Add(string.Join(",", run.souls));
                run.orderPending = false;
                run = WorkDay(run);
                var market = shop.Enter(run.NextReport(ReportCommand.Pay));
                CollectionAssert.AreEqual(new[] { 1, 2, 7 }, new ArraySegment<int>(market.stock, 0, 3));
                choices.Add(string.Join(",", market.stock));
                fourth.Add(market.stock[3]);
            }
            Assert.Greater(rivers.Count, 60);
            Assert.Greater(choices.Count, 32);
            Assert.Greater(fourth.Count, 4);
        }

        [TestCase(0, 0, "인양 없이 업무 보고")]
        [TestCase(4, 35, "할당 미달 조기 보고")]
        [TestCase(5, 35, "인양 기회 소진")]
        public void ExecutionPreservesCauseAndCannotPayAgain(int attempts, int pay, string cause)
        {
            var run = rules.StartDay(45);
            run.actionId = attempts;
            run.delivered = attempts * 2;
            run.earnings = pay;
            run.report = attempts == 5 ? ReportStage.Executed : ReportStage.Review;
            var result = attempts == 5 ? run : run.NextReport(ReportCommand.Surrender);
            Assert.IsTrue(result.IsValid() && result.IsExecuted);
            Assert.AreEqual(cause, result.ExecutionReason);
            Assert.AreEqual(36 - pay, result.Shortfall);
            Assert.IsNull(result.NextReport(ReportCommand.Pay));
            Assert.IsNull(result.NextReport(ReportCommand.Open));
        }

        [Test]
        public void CompareRunsFromSameSeeds()
        {
            // 같은 시드에서 실제 가능한 가로 드래그를 전부 비교한다.
            int[][] gear = { new[] { 1, 0, 1, 0 }, new[] { 0, 2, 2, 0 }, new[] { 0, 0, 1, 2 } };
            int[][] charms = { new[] { 25, 28, 6, 11, 1, 2 }, new[] { 26, 27, 5, 8, 10, 7 }, new[] { 7, 22, 15, 16, 13, 14 } };
            string[] names = { "연속", "삼색", "안전" };
            var csv = new StringBuilder("policy,seed,day,pay,quota,beforeShop,wallet,gear,item,delivered,passed\n");
            for (int policy = 0; policy < names.Length; policy++)
            for (int seed = 1; seed <= 64; seed++)
            {
                var state = rules.StartRun(seed, false);
                state.orderPending = false;
                int step = 0;
                for (int day = 1; day <= 7; day++)
                {
                    var done = WorkDay(state);
                    Assert.IsTrue(done.IsValid());
                    int upgrade = -1, item = 0;
                    var paid = done.IsExecuted ? done : done.NextReport(ReportCommand.Pay);
                    var market = paid;
                    if (!paid.IsCleared && !paid.IsExecuted)
                    {
                        market = shop.Enter(paid);
                        market.promotionPending = false;
                        if (step < gear[policy].Length)
                        {
                            var upgraded = shop.Upgrade(market, gear[policy][step]);
                            if (upgraded != null)
                            {
                                market = upgraded;
                                upgrade = gear[policy][step++];
                            }
                        }
                        foreach (int id in charms[policy])
                        {
                            var bought = shop.Purchase(market, id);
                            if (bought == null) continue;
                            item = id;
                            market = bought;
                            break;
                        }
                        state = shop.StartTomorrow(market);
                        state.briefingPending = false;
                    }
                    csv.AppendLine($"{names[policy]},{seed},{day},{done.earnings},{done.Quota},{paid.wallet},{market.wallet},{upgrade},{item},{done.delivered},{(done.IsExecuted ? 0 : 1)}");
                    if (paid.IsExecuted || paid.IsCleared) break;
                }
            }
            File.WriteAllText(Path.Combine("Temp", "Phase8Runs.csv"), csv.ToString());
        }

        private ShiftProgress WorkDay(ShiftProgress state)
        {
            while (state.CanHaul)
            {
                int best = -1, start = 0;
                for (int i = 0; i < state.souls.Length; i++)
                {
                    if (i % 8 + state.Capacity > 8) continue;
                    if (state.day == 1 && state.actionId == 0 && i > 0) break;
                    DrawRow(state, i);
                    int pay = rules.Preview(state, state.equipped).Pay;
                    if (pay <= best) continue;
                    start = i;
                    best = pay;
                }
                DrawRow(state, start);
                var haul = rules.Preview(state, state.equipped);
                Assert.AreEqual(best, haul.Pay);
                state = rules.Resolve(state, haul);
                Assert.IsNotNull(state);
            }
            return state;
        }

        private void DrawRow(ShiftProgress state, int start)
        {
            rules.Prepare(state);
            int end = start + state.Capacity - 1;
            rules.Sweep(HaulRules.X(start), HaulRules.Y(start), HaulRules.X(end), HaulRules.Y(end));
        }
    }
}
