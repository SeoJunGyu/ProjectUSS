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
            state = rules.StartDay(22, 1);
            state.equipped = new[] { 25, 7 };
            var before = state.Copy();
            rules.Sweep(164, 152, 572, 152);
            var haul = rules.Preview(state, state.equipped);
            Assert.AreEqual(3, haul.chains);
            Assert.AreEqual(10, haul.collected);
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
