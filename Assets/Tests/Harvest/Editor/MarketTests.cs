using System;
using System.IO;
using AfterRiver.Harvest;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class MarketTests
    {
        private FerryTable table;
        private MarketRules shop;
        private HaulRules rules;
        private ShiftProgress paid;

        [SetUp]
        public void Setup()
        {
            table = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            rules = new HaulRules(table);
            shop = new MarketRules(table, rules);
            paid = rules.StartDay(29);
            paid.report = ReportStage.Settled;
            paid.actionId = 5;
            paid.delivered = 20;
            paid.earnings = 86;
            paid.wallet = 50;
        }

        [Test]
        public void RefreshExcludesPreviousOffersAndOwnedItems()
        {
            for (int seed = 1; seed <= 1000; seed++)
            {
                paid.randomState = seed;
                var market = shop.Enter(paid);
                CollectionAssert.AreEqual(new[] { 1, 2, 7 }, new ArraySegment<int>(market.stock, 0, 3));
                Assert.IsTrue(market.IsValid());
                CollectionAssert.AreEqual(market.stock, shop.Enter(paid).stock);
                market = shop.Purchase(market, 1);
                Assert.IsNull(shop.Purchase(market, 1));
                market.wallet = 3;
                Assert.IsNull(shop.Refresh(market));
                Assert.IsNull(shop.Purchase(market, 7));
                market.wallet = 4;
                var fresh = shop.Refresh(market);
                Assert.AreEqual(0, fresh.wallet);
                Assert.IsNull(shop.Refresh(fresh));
                Assert.IsTrue(fresh.IsValid());
                foreach (int id in fresh.stock) CollectionAssert.DoesNotContain(market.stock, id);
                foreach (int id in market.stock) Assert.IsTrue(MarketRules.CanSell(id, paid.day));
                foreach (int id in fresh.stock) Assert.IsTrue(MarketRules.CanSell(id, paid.day));
            }
        }

        [TestCase(3, 3)]
        [TestCase(5, 3)]
        [TestCase(20, 3)]
        [TestCase(21, 5)]
        public void LockedOffersStayOutOfOldAndNewShelves(int item, int unlockDay)
        {
            paid.day = unlockDay - 1;
            var saved = shop.Enter(paid);
            saved.stock = new[] { item, 1, 2, 7, 23, 24 };
            Assert.IsNull(shop.Purchase(saved, item));
            var unlocked = saved.Copy();
            unlocked.day = unlockDay;
            Assert.IsNotNull(shop.Purchase(unlocked, item));
            shop.RestoreStock(saved);
            CollectionAssert.DoesNotContain(saved.stock, item);
            CollectionAssert.DoesNotContain(saved.stock, 23);
            CollectionAssert.DoesNotContain(saved.stock, 24);
            Assert.AreEqual(6, new System.Collections.Generic.HashSet<int>(saved.stock).Count);
            Assert.AreEqual(50, saved.wallet);
            Assert.AreEqual(7, saved.stock[3]);
            Assert.IsFalse(saved.restocked);
        }

        [TestCase(1, 4)]
        [TestCase(3, 5)]
        [TestCase(5, 6)]
        public void FullBagRequiresReturnWithoutRefund(int day, int size)
        {
            paid.day = day;
            paid.earnings = Math.Max(paid.Quota, paid.delivered * 2);
            paid.equipped = new int[size];
            for (int i = 0; i < size; i++) paid.equipped[i] = i + 10;
            var market = shop.Enter(paid);
            Assert.IsTrue(market.IsValid());
            int item = market.stock[0];
            Assert.IsNull(shop.Purchase(market, item));
            Assert.IsNull(shop.Purchase(market, item, size));
            var swapped = shop.Purchase(market, item, size - 1);
            Assert.AreEqual(50 - table.charms[item - 1].cost, swapped.wallet);
            Assert.AreEqual(item, swapped.equipped[size - 1]);
            Assert.AreEqual(50, market.wallet);
            Assert.IsTrue(swapped.IsValid());
        }

        [Test]
        public void BoughtGearActivatesOnTomorrowAndSlotsPayOnce()
        {
            var open = shop.Enter(paid);
            var next = shop.StartTomorrow(shop.Purchase(shop.Purchase(open, 1), 7));
            Assert.AreEqual(31, next.wallet);
            Assert.AreEqual(2, next.day);
            Assert.AreEqual(56, next.Quota);
            Assert.IsTrue(next.IsValid());
            rules.Sweep(164, 152, 572, 152);
            Assert.AreEqual(15, rules.Preview(next, next.equipped).Pay);
            var example = rules.StartComparison();
            Assert.AreEqual(26, rules.Preview(example, new[] { 1, 6, 11 }).Pay);
            Assert.AreEqual(28, rules.Preview(example, new[] { 1, 6, 11, 7 }).Pay);
            Assert.AreEqual(28, rules.Preview(example, new[] { 7, 11, 6, 1, 1 }).Pay);
            Assert.AreEqual(63, rules.Preview(example, new[] { 1, 11, 6, 7, 8, 21 }).lit);
        }

        private static int[] Numbers(string field) => Array.ConvertAll(field.Split(' '), int.Parse);

        [Test]
        public void CompareThousandHandsAndCoverEveryCharm()
        {
            string path = Path.Combine(Application.dataPath, "../Docs/Phase6/Cases.csv");
            var lines = File.ReadAllLines(path);
            Assert.AreEqual(1001, lines.Length);
            int active = 0, inactive = 0;
            for (int row = 1; row < lines.Length; row++)
            {
                var cells = lines[row].Split(',');
                int[] hand = Numbers(cells[4]), items = Numbers(cells[5]);
                var state = rules.StartDay(row, int.Parse(cells[1]), false);
                state.actionId = int.Parse(cells[2]);
                state.earnings = int.Parse(cells[3]);
                Array.Copy(hand, state.souls, hand.Length);
                rules.Clear();
                rules.Sweep(164, 152, HaulRules.X(hand.Length - 1), 152);
                int extras = int.Parse(cells[6]);
                var result = rules.Preview(state, items, extras);
                Assert.AreEqual(int.Parse(cells[7]), result.Subtotal, lines[row]);
                Assert.AreEqual(int.Parse(cells[8]), result.percent, lines[row]);
                Assert.AreEqual(int.Parse(cells[9]), result.lit, lines[row]);
                Assert.AreEqual(int.Parse(cells[10]), result.Pay, lines[row]);
                for (int i = 0; i < items.Length; i++)
                {
                    if ((result.lit & (1 << i)) != 0) active |= 1 << (items[i] - 1);
                    else inactive |= 1 << (items[i] - 1);
                }
                Array.Reverse(items);
                Assert.AreEqual(result.Pay, rules.Preview(state, items, extras).Pay);
            }
            Assert.AreEqual(0xFFFFFF, active);
            Assert.AreEqual(0xFFFFFF, inactive);
        }
    }
}
