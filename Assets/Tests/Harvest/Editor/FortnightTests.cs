using System;
using AfterRiver.Saves;
using AfterRiver.Harvest;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public class FortnightTests
    {
        private FerryTable data;
        private HaulRules rules;
        private MarketRules market;

        [SetUp]
        public void Setup()
        {
            data = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            rules = new HaulRules(data);
            market = new MarketRules(data, rules);
        }

        [Test]
        public void BoardCentersAndInputBoundaryMatch()
        {
            var state = rules.StartDay(1);
            Assert.AreEqual(40, state.souls.Length);
            for (int i = 0; i < state.souls.Length; i++)
                Assert.AreEqual(i, HaulRules.Near(HaulRules.X(i), HaulRules.Y(i)));

            Assert.AreEqual(0, HaulRules.Near(130, 152));
            Assert.AreEqual(-1, HaulRules.Near(129, 152));
            Assert.IsFalse(rules.Sweep(129, 152, 129, 152));
            Assert.IsTrue(rules.Sweep(130, 152, 130, 152));
        }

        [Test]
        public void OfferingOnlyTaxesSurplusBeyondExemption()
        {
            var state = rules.StartDay(1, 4);
            state.earnings = state.Quota + 100;
            Assert.AreEqual(0, state.Offering);
            state = rules.StartDay(1, 5);
            state.earnings = state.Quota + 80;
            Assert.AreEqual(0, state.Offering);
            state.earnings += 9;
            Assert.AreEqual(7, state.Offering);
            Assert.AreEqual(82, state.NetIncome);
        }

        [Test]
        public void CorkOddsMatchEveryStoredRoll()
        {
            var state = rules.StartDay(1, 5);
            state.gearLevels[GearRules.CorkIndex] = 1;
            rules.Sweep(164, 152, 572, 152);
            var sealedBottle = rules.SealBottle(state);
            int escapes = 0;
            for (int roll = 1; roll <= GearRules.CorkOutcomes; roll++)
            {
                sealedBottle.uncorkRoll = roll;
                Assert.IsTrue(sealedBottle.IsValid());
                var haul = rules.Choose(sealedBottle, true);
                Assert.AreEqual(roll == 4, haul.Escaped);
                if (haul.Escaped) escapes++;
            }
            Assert.AreEqual(GearRules.FailurePercent, 100 * escapes / GearRules.CorkOutcomes);
            Assert.AreEqual(75, GearRules.SuccessPercent);
        }

        private Haul Select(ShiftProgress state, params int[] ids)
        {
            Array.Copy(ids, state.souls, ids.Length);
            rules.Prepare(state);
            rules.Sweep(164, 152, HaulRules.X(ids.Length - 1), 152);
            return rules.Preview(state, state.equipped);
        }

        [TestCase(31, 0, 5)]
        [TestCase(32, 1, 3)]
        [TestCase(33, 2, 4)]
        [TestCase(34, 0, 5)]
        [TestCase(35, 1, 3)]
        [TestCase(36, 2, 4)]
        [TestCase(37, 0, 1, 2)]
        [TestCase(38, 0, 1, 5)]
        [TestCase(39, 0, 1, 0, 1)]
        [TestCase(40, 5)]
        [TestCase(41, 0, 3)]
        [TestCase(42, 0, 1, 2, 3, 4)]
        public void NewItemTriggers(int id, params int[] hand)
        {
            var run = rules.StartDay(4, 12);
            run.equipped = new[] { id };
            run.gearLevels[0] = 1;
            var haul = Select(run, hand);
            Assert.AreEqual(1, haul.lit);
            Assert.AreEqual(0, haul.itemLoss);
            Assert.AreEqual(data.charms[id - 1].pull > 0, haul.chains > 0);
            Assert.AreEqual(data.charms[id - 1].percent, haul.percent);
            Assert.IsTrue(rules.Resolve(run, haul).IsValid());
        }

        [TestCase(5, 0, 1)]
        [TestCase(6, 1, 3)]
        [TestCase(7, 2, 4)]
        [TestCase(8, 0, 1, 2)]
        [TestCase(9, 0, 1, 2, 3)]
        [TestCase(10, 0, 3)]
        [TestCase(11, 0, 1, 5)]
        [TestCase(12, 0, 1, 2)]
        [TestCase(13, 0, 0, 3)]
        [TestCase(14, 0, 1, 2, 3)]
        public void TrialOnlyChecksDirectPicks(int day, params int[] hand)
        {
            var run = rules.StartDay(7, day);
            Assert.AreEqual(0, Select(run, hand).trialLoss);
            run.gearLevels[1] = 2;
            run.equipped = new[] { 28 };
            var missed = day == 6 ? Select(run, 0, 0, 0) : Select(run, 1, 1, 1);
            Assert.Greater(missed.collected, 3);
            Assert.AreEqual(Trial.Loss(day), missed.trialLoss);
            Assert.AreEqual(missed.Subtotal * (100 - missed.trialLoss) / 100, missed.Pay);
            Assert.AreEqual(0, run.earnings);
        }

        [Test]
        public void NewAndOldIdsDoNotCollide()
        {
            var state = rules.StartDay(9, 11);
            state.equipped = new[] { 1, 33, 39, 40 };
            Assert.IsTrue(state.IsValid());
            var result = Select(state, 2, 4, 0, 0);
            Assert.AreEqual(3, result.lit);
            Assert.AreEqual(35, result.itemLoss);
            Assert.AreEqual(12, result.missed);
            state.equipped[2] = 33;
            Assert.IsFalse(state.IsValid());
        }

        [Test]
        public void BothContractsSettleOnceAndRestore()
        {
            foreach (bool extended in new[] { false, true })
            {
                var run = rules.StartDay(3, 1, extended);
                int paid = 0;
                for (int i = 1; i <= run.LastDay; i++)
                {
                    run.gearLevels = new[] { 2, 2, 2, 2, 2 };
                    run.briefingPending = false;
                    run.actionId = 5;
                    run.earnings = run.Quota + 100;
                    run.delivered = run.earnings / 6;
                    run.report = ReportStage.Review;
                    Assert.IsTrue(run.IsValid());
                    int contribution = extended && i >= 5 ? 16 : 0;
                    Assert.AreEqual(contribution, run.Offering);
                    int wallet = run.wallet;
                    run = run.NextReport(ReportCommand.Pay);
                    paid += run.Quota + contribution;
                    Assert.AreEqual(wallet + 100 - contribution, run.wallet);
                    Assert.IsNull(run.NextReport(ReportCommand.Pay));
                    run = JsonUtility.FromJson<ShiftProgress>(JsonUtility.ToJson(run));
                    Assert.IsTrue(run.IsValid());
                    Assert.AreEqual(paid, run.TotalPaid);
                    Assert.AreEqual(i == run.LastDay, run.IsCleared);
                    if (run.IsCleared) break;
                    run = market.StartTomorrow(market.Enter(run));
                    Assert.AreEqual(paid, run.TotalPaid);
                }
                if (!extended) Assert.AreEqual(720, paid);
            }
        }

        [Test]
        public void EveryIconHasOneCell()
        {
            var rows = Resources.Load<TextAsset>("FirstShift/ChainIcons").text.Trim().Split('\n');
            Assert.AreEqual(data.charms.Length - 24, rows.Length);
            foreach (string row in rows) Assert.AreEqual(144, row.Trim().Length);
        }
    }
}
