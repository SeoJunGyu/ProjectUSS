using AfterRiver.Harvest;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class ChainTests
    {
        private HaulRules rules;
        private ShiftProgress state;
        private FerryTable table;

        [SetUp]
        public void Setup()
        {
            table = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            rules = new HaulRules(table);
            state = rules.StartDay(32, 5);
        }

        [TestCase(25, 0, 3)]
        [TestCase(26, 1, 4)]
        [TestCase(27, 2, 5)]
        [TestCase(28, 6, 6)]
        [TestCase(29, 6, 1)]
        [TestCase(30, 0, 2)]
        public void FirstCall(int id, int first, int last)
        {
            state.equipped = new[] { id };
            state.souls[0] = first;
            state.souls[1] = last;
            rules.Sweep(164, 152, 300, 152);
            var result = rules.Preview(state, state.equipped);
            Assert.AreEqual(2, rules.WaveSize(1));
            Assert.AreEqual(1, result.lit);
            Assert.AreEqual(0, result.percent);
            Assert.AreEqual(2 + 2 * result.chains, result.collected);
            state.souls[0] = 3;
            state.souls[1] = 1;
            Assert.AreEqual(0, rules.Preview(state, state.equipped).chains);
        }

        [Test]
        public void RefillBeforeNextCallAndChargeOnce()
        {
            state = rules.StartDay(2446, 2);
            state.equipped = new[] { 25, 7 };
            var before = state.Copy();
            rules.Sweep(164, 152, 572, 152);
            var haul = rules.Preview(state, state.equipped);
            Assert.AreEqual(6, haul.chains);
            Assert.IsFalse(haul.Continues);
            Assert.AreEqual(16, haul.collected);
            Assert.AreEqual(8, haul.percent);
            Assert.AreEqual(before.randomState, state.randomState);
            CollectionAssert.AreEqual(before.souls, state.souls);
            int principal = 0;
            bool pickedAgain = false;
            long picked = 0;
            for (int w = 0; w <= haul.chains; w++)
            {
                long current = 0;
                for (int i = 0; i < rules.WaveSize(w); i++)
                {
                    int slot = rules.Pick(w, i);
                    Assert.AreEqual(0, current & (1L << slot));
                    current |= 1L << slot;
                    principal += table.spirits[before.souls[slot]].@base;
                    before.souls[slot] = rules.Replacement(w, i);
                }
                pickedAgain |= (picked & current) != 0;
                picked |= current;
            }
            Assert.IsTrue(pickedAgain);
            Assert.AreEqual(principal, haul.principal);
            var next = rules.Resolve(state, haul);
            Assert.IsTrue(next.IsValid());
            CollectionAssert.AreEqual(before.souls, next.souls);
            Assert.AreEqual(1, next.actionId);
            Assert.AreEqual(haul.Pay, next.earnings);
        }

        [Test]
        public void ContinueUntilMissOnFinalAttempt()
        {
            state = rules.StartDay(404, 8);
            state.equipped = new[] { 25, 26, 27, 28, 34, 7 };
            state.randomState = 404;
            for (int i = 0; i < 40; i++) state.souls[i] = (i + 4) % 12;
            System.Array.Copy(new[] { 0, 3, 0, 1, 2, 3, 5, 4 }, state.souls, 8);
            state.actionId = 4;
            state.delivered = 20;
            state.earnings = 60;
            rules.Sweep(164, 152, 572, 152);
            var first = rules.Preview(state, state.equipped);
            var next = rules.Resolve(state, first);
            Assert.IsTrue(first.Continues);
            Assert.AreEqual(ReportStage.Executed, next.report);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(next.IsValid());
                next = rules.ContinueChain(next, first, out first);
                Assert.IsNotNull(next);
            }
            Assert.AreEqual(17, first.chains);
            Assert.IsFalse(first.Continues);
            Assert.AreEqual(96, first.collected);
            Assert.AreEqual(302, next.earnings);
            Assert.AreEqual(116, next.delivered);
            Assert.AreEqual(589250401, next.randomState);
            Assert.AreEqual(5, next.actionId);
            Assert.AreEqual(ReportStage.Review, next.report);
            Assert.IsTrue(next.IsValid());
            Assert.IsNull(rules.ContinueChain(next, first, out _));
        }

        [Test]
        public void PerpetualCombinationUsesBoundedWorkAndOneAttempt()
        {
            state = rules.StartDay(48, 8);
            state.equipped = new[] { 25, 26, 27, 34, 35, 36 };
            rules.Sweep(164, 152, 572, 152);
            var haul = rules.Preview(state, state.equipped);
            var next = rules.Resolve(state, haul);
            for (int batch = 1; batch <= 128; batch++)
            {
                Assert.IsTrue(haul.Continues);
                Assert.AreEqual(batch * HaulRules.BatchSize, haul.chains);
                Assert.AreEqual(1, next.actionId);
                Assert.AreEqual(haul.Pay, next.earnings);
                Assert.AreEqual(haul.collected, next.delivered);
                Assert.IsTrue(next.IsValid());
                if (batch < 128) next = rules.ContinueChain(next, haul, out haul);
            }
            var restored = JsonUtility.FromJson<ShiftProgress>(JsonUtility.ToJson(next));
            Assert.IsTrue(restored.IsValid());
            var shop = new MarketRules(table, rules);
            var market = shop.Enter(restored.NextReport(ReportCommand.Open).NextReport(ReportCommand.Pay));
            market.equipped = new[] { 1, 2, 3, 4, 5, 6 };
            Assert.IsTrue(market.IsValid());
            Assert.IsTrue(shop.StartTomorrow(market).IsValid());
        }

        [Test]
        public void KeepForecastAndReloadAgree()
        {
            state.gearLevels = new[] { 2, 2, 2, 2, 2 };
            state.equipped = new[] { 25, 26, 27, 28, 29, 30 };
            System.Array.Copy(new[] { 0, 3, 6, 1, 2, 2 }, state.souls, 6);
            rules.Prepare(state);
            rules.Sweep(164, 152, 844, 152);
            var before = rules.Preview(state, state.equipped);
            var bottle = rules.SealBottle(state);
            var keep = rules.Forecast(bottle, BottleChoice.Keep);
            Assert.AreEqual(before.Pay, keep.Pay);
            var success = rules.Forecast(bottle, BottleChoice.Double);
            Assert.AreEqual(36, success.initial);
            Assert.Greater(success.collected, 36);
            Assert.IsTrue(rules.Resolve(bottle, success).IsValid());
            bottle.uncorkRoll = 4;
            var loss = rules.Choose(bottle, true);
            Assert.AreEqual(0, loss.chains);
            Assert.AreEqual(9, loss.collected);
            bottle.uncorkRoll = 2;
            var restored = JsonUtility.FromJson<ShiftProgress>(JsonUtility.ToJson(bottle));
            Assert.AreEqual(success.Pay, rules.Choose(restored, true).Pay);
            Assert.IsTrue(rules.Resolve(restored, success).IsValid());
        }

        [Test]
        public void ShopAndTales()
        {
            var shop = new MarketRules(table, rules);
            state = rules.StartDay(55, 1);
            state.delivered = 18;
            state.actionId = 5;
            state.report = ReportStage.Settled;
            state.earnings = 70;
            state.wallet = 34;
            var market = shop.Enter(state);
            if (System.Array.IndexOf(market.stock, 25) < 0) market.stock[3] = 25;
            var purchased = shop.Purchase(market, 25);
            Assert.AreEqual(19, purchased.wallet);
            Assert.AreEqual(25, shop.StartTomorrow(purchased).equipped[0]);
            Assert.IsFalse(MarketRules.CanSell(26, 1));
            Assert.IsFalse(MarketRules.CanSell(30, 2));
            Assert.IsTrue(MarketRules.CanSell(30, 3));
            foreach (var soul in table.spirits) Assert.AreEqual(3, soul.tale.Split('\n').Length);
        }
    }
}
