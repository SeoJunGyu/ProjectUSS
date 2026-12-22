using System;
using System.IO;
using AfterRiver.Harvest;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class WeekTests
    {
        private HaulRules rules;
        private MarketRules shop;
        private ShiftProgress state;

        [SetUp]
        public void Setup()
        {
            var data = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            rules = new HaulRules(data);
            shop = new MarketRules(data, rules);
            state = rules.StartDay(42, 3);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RepeatChoiceCarriesButStoryResets(bool open)
        {
            state.gearLevels[4] = 1;
            state.repeatBottleChoice = true;
            state.lastBottleOpen = open;
            state.dailyStoryRead = true;
            state.report = ReportStage.Market;
            var day = shop.StartTomorrow(state);
            Assert.AreEqual(open, day.lastBottleOpen);
            Assert.IsTrue(day.repeatBottleChoice);
            Assert.IsTrue(day.briefingPending);
            Assert.IsFalse(day.dailyStoryRead);
            Assert.IsFalse(rules.StartDay(1).repeatBottleChoice);
        }

        [Test]
        public void ReloadEachTransactionWithoutDoublePay()
        {
            var folder = Path.Combine(Application.temporaryCachePath, "WeekTests", Guid.NewGuid().ToString("N"));
            var save = new SaveService(folder);
            ShiftProgress SaveAndReload(ShiftProgress next)
            {
                Assert.IsNotNull(next);
                Assert.IsTrue(save.SaveShift(next), save.Error);
                save = new SaveService(folder);
                Assert.IsTrue(save.LoadProfile(), save.Error);
                var loaded = save.Current.shifts[0];
                Assert.AreEqual(JsonUtility.ToJson(next), JsonUtility.ToJson(loaded));
                return loaded;
            }

            try
            {
                var river = rules.StartDay(12);
                river.actionId = 5;
                river.earnings = 76;
                river.delivered = 20;
                var review = SaveAndReload(river.NextReport(ReportCommand.Open));
                long revision = save.Current.sequence;
                Assert.IsTrue(save.TryReport(ReportCommand.Pay, revision));
                Assert.IsFalse(save.TryReport(ReportCommand.Pay, revision));
                Assert.IsTrue(save.LoadProfile());
                var paid = save.Current.shifts[0];
                Assert.AreEqual(40, paid.wallet);
                Assert.AreEqual(ReportStage.Review, review.report);
                Assert.IsNull(paid.NextReport(ReportCommand.Pay));
                paid.merchantPending = false;
                var shopState = SaveAndReload(shop.Enter(paid));
                var bought = SaveAndReload(shop.Purchase(shopState, 7));
                var upgraded = SaveAndReload(shop.Upgrade(bought, 0));
                var restocked = SaveAndReload(shop.Refresh(upgraded));
                Assert.IsNull(shop.Refresh(restocked));
                var tomorrow = SaveAndReload(shop.StartTomorrow(restocked));
                Assert.AreEqual(7, tomorrow.wallet);
                Assert.AreEqual(river.runId, tomorrow.runId);
                Assert.AreEqual(20, tomorrow.previousDelivered);
                Assert.AreEqual(2, tomorrow.day);

                shopState.equipped = new[] { 1, 11, 6, 7 };
                var exchanged = SaveAndReload(shop.Purchase(shopState, 2, 1));
                CollectionAssert.AreEqual(new[] { 1, 2, 6, 7 }, exchanged.equipped);
                Assert.AreEqual(30, exchanged.wallet);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void CarryAfterShopping()
        {
            state = rules.StartDay(12);
            state.report = ReportStage.Settled;
            state.actionId = 5;
            state.earnings = 76;
            state.delivered = 20;
            state.wallet = 40;
            var market = shop.Enter(state);
            var bought = shop.Purchase(market, 7);
            var gear = shop.Upgrade(bought, 0);
            Assert.IsNull(shop.Upgrade(gear, 0));
            Assert.AreEqual(0, market.gearLevels[0]);
            Assert.AreEqual(11, gear.wallet);
            var day = shop.StartTomorrow(gear);
            Assert.AreEqual(5, day.Capacity);
            Assert.AreEqual(20, day.previousDelivered);
            Assert.AreEqual(11, day.wallet);
            Assert.IsFalse(day.restocked);
            Assert.AreEqual(0, day.earnings);
            Assert.AreEqual(18, new Haul { principal = 17, percent = 8 }.Pay);
            Assert.IsTrue(day.IsValid());
        }

        [Test]
        public void CheckDirectCharmsAfterUpgradingBottle()
        {
            state.gearLevels = new[] { 1, 2, 0, 0, 2 };
            state.equipped = new[] { 7, 22 };
            Array.Copy(new[] { 0, 3, 0, 1, 2 }, state.souls, 5);
            rules.Prepare(state);
            rules.Sweep(164, 152, 572, 152);
            var protectedHaul = rules.Forecast(state, BottleChoice.Escape);
            Assert.AreEqual(4, protectedHaul.collected);
            Assert.AreEqual(0, protectedHaul.lit);
            state.gearLevels[1] = 0;
            Assert.AreEqual(2, rules.Forecast(state, BottleChoice.Keep).lit);
            rules.Sweep(572, 152, 708, 152);
            Assert.AreEqual(3, rules.Forecast(state, BottleChoice.Keep).lit);
        }

        [Test]
        public void LampChecksBeforeCork()
        {
            state.gearLevels = new[] { 2, 1, 2, 2, 1 };
            Assert.AreEqual(7, HaulRules.GatherCount(state, 5, true, false));
            Assert.AreEqual(12, HaulRules.GatherCount(state, 6, true, false));
            Assert.AreEqual(16, HaulRules.GatherCount(state, 6, true, true));
            Assert.IsTrue(MarketRules.CanSell(23, state));
            Assert.IsTrue(MarketRules.CanSell(24, state));
        }

        [Test]
        public void CombineBothPatternsAndGatherThirtySix()
        {
            state.gearLevels = new[] { 2, 2, 2, 2, 2 };
            state.equipped = new[] { 23, 24 };
            Array.Copy(new[] { 0, 3, 0, 1, 2, 3 }, state.souls, 6);
            rules.Prepare(state);
            rules.Sweep(164, 152, 1116, 152);
            var sealedState = rules.SealBottle(state);
            sealedState.uncorkRoll = 1;
            var normal = rules.Choose(sealedState, false);
            Assert.AreEqual(18, normal.collected);
            var doubled = rules.Choose(sealedState, true);
            Assert.AreEqual(36, doubled.collected);
            Assert.AreEqual(3, doubled.lit);
            Assert.AreEqual(normal.allowance, doubled.allowance);
            Assert.AreEqual(13, rules[6]);
            int sum = 0;
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < doubled.collected; i++)
            {
                Assert.IsTrue(seen.Add(rules[i]));
                sum += new[] { 2, 2, 2, 3, 3, 3, 4 }[state.souls[rules[i]]];
            }
            Assert.AreEqual(sum, doubled.principal);
            Assert.IsTrue(rules.Resolve(sealedState, doubled).IsValid());
        }

        [TestCase(1, 0)]
        [TestCase(2, 2)]
        public void LostSoulsKeepEarlierPayAndRoundDown(int level, int remaining)
        {
            state.gearLevels = new[] { 1, 0, 0, 0, level };
            state.actionId = 1;
            state.earnings = 12;
            state.delivered = 4;
            Array.Copy(new[] { 0, 3, 0, 1, 2 }, state.souls, 5);
            rules.Prepare(state);
            rules.Sweep(164, 152, 708, 152);
            var pending = rules.SealBottle(state);
            pending.uncorkRoll = 4;
            Assert.IsNull(pending.NextReport(ReportCommand.Open));
            var loss = rules.Choose(pending, true);
            Assert.AreEqual(remaining, loss.collected);
            Assert.AreEqual(level == 1 ? 0 : 7, loss.Pay);
            var next = rules.Resolve(pending, loss);
            Assert.AreEqual(2, next.actionId);
            Assert.AreEqual(12 + loss.Pay, next.earnings);
            Assert.IsFalse(next.IsChoosing);
            Assert.IsTrue(next.lastBottleOpen, "실패해도 마개를 연 선택이 유지된다");
            Assert.IsTrue(next.IsValid());
        }

        [Test]
        public void ReloadDoesNotReroll()
        {
            state.gearLevels[4] = 1;
            rules.Prepare(state);
            rules.Sweep(164, 152, 572, 152);
            var pending = rules.SealBottle(state);
            string folder = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            var save = new SaveService(folder);
            Assert.IsTrue(save.SaveShift(pending));
            var backup = new SaveService(folder);
            Assert.IsTrue(backup.LoadProfile(), backup.Error);
            var restored = backup.Current.shifts[0];
            Assert.IsNull(rules.SealBottle(restored));
            Assert.AreEqual(pending.uncorkRoll, restored.uncorkRoll);
            Assert.AreEqual(rules.Choose(pending, true).Pay, rules.Choose(restored, true).Pay);
            Assert.AreEqual(pending.randomState, restored.randomState);
            File.Delete(Path.Combine(folder, "slot.json"));
            Directory.Delete(folder);
        }

        [Test]
        public void RestoreVersionNineWithoutGearFields()
        {
            state = rules.StartDay(17533);
            state.tutorialRun = true;
            state.actionId = 5;
            state.delivered = 20;
            state.earnings = 60;
            state.report = ReportStage.Review;
            var profile = new PlayerProfile
            {
                version = 9, sequence = 6, savedUtc = DateTime.UtcNow.ToString("O"),
                shifts = new[] { state }, firstHaulComplete = true
            };
            // 구버전 파일에는 장비부터 승진까지 다섯 필드가 모두 없다.
            string body = JsonUtility.ToJson(profile, true);
            int start = body.IndexOf("\"gearLevels\"", StringComparison.Ordinal);
            int end = body.IndexOf("\"souls\"", StringComparison.Ordinal);
            string original = body.Remove(start, end - start);
            string folder = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string path = Path.Combine(folder, "slot.json");
                File.WriteAllText(path, original);
                var save = new SaveService(folder);
                Assert.IsTrue(save.LoadProfile(), save.Error);
                Assert.AreEqual(original, File.ReadAllText(path));
                var review = save.Current.shifts[0];
                CollectionAssert.AreEqual(new int[5], review.gearLevels);
                Assert.IsFalse(review.IsChoosing);
                Assert.IsTrue(save.SaveShift(review.NextReport(ReportCommand.Pay)), save.Error);
                var later = new SaveService(folder);
                Assert.IsTrue(later.LoadProfile(), later.Error);
                Assert.AreEqual(24, later.Current.shifts[0].wallet);
                Assert.IsNull(later.Current.shifts[0].NextReport(ReportCommand.Pay));
            }
            finally
            {
                File.Delete(Path.Combine(folder, "slot.json"));
                File.Delete(Path.Combine(folder, "slot.bak"));
                File.Delete(Path.Combine(folder, "slot.tmp"));
                Directory.Delete(folder);
            }
        }

        [Test]
        public void LegacySeventhPaymentEndsWork()
        {
            state = rules.StartDay(56, 7, false);
            state.actionId = 5;
            state.earnings = 184;
            state.delivered = 24;
            state.gearLevels[0] = 1;
            state.report = ReportStage.Review;
            var last = state.NextReport(ReportCommand.Pay);
            Assert.IsTrue(last.IsCleared && last.IsValid());
            Assert.AreEqual(720, last.TotalPaid);
            Assert.AreEqual("수석", last.Rank);
            Assert.IsNull(last.NextReport(ReportCommand.Pay));
            Assert.IsNull(shop.Enter(last));
        }
    }
}
