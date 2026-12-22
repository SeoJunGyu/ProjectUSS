using AfterRiver.Saves;
using AfterRiver.Harvest;
using UnityEngine;
using NUnit.Framework;
using System.IO;

namespace AfterRiver.Tests
{
    public sealed class HaulRulesTests
    {
        private HaulRules rules;
        private ShiftProgress shift;

        [SetUp]
        public void Setup()
        {
            var data = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            rules = new HaulRules(data);
            shift = rules.StartDay(123);
        }

        [Test]
        public void OpeningBoardIncludesEverySpiritSpeakingToday()
        {
            var data = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            for (int day = 1; day <= 7; day++)
            {
                for (int seed = 1; seed <= 100; seed++)
                {
                    var board = rules.StartDay(seed, day);
                    for (int id = 0; id < data.spirits.Length; id++)
                    {
                        int firstDay = data.spirits[id].firstDay;
                        if (firstDay < day) continue;
                        Assert.AreEqual(firstDay == day, System.Array.IndexOf(board.souls, id) >= 0);
                    }
                }
            }
        }

        [Test]
        public void FirstHaulRequiresFourInOrderAndSuccessfulWrite()
        {
            var directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                var service = new SaveService(directory);
                Assert.IsTrue(service.SaveShift(shift), service.Error);
                var empty = System.Array.Empty<int>();
                rules.Sweep(164, 152, 300, 152);
                Assert.IsTrue(rules.FollowsFirstRoute());
                Assert.IsFalse(rules.TryCommit(shift, rules.Preview(shift, empty), service));
                rules.Clear();
                rules.Sweep(572, 152, 164, 152);
                Assert.IsFalse(rules.FollowsFirstRoute());
                Assert.IsFalse(rules.TryCommit(shift, rules.Preview(shift, empty), service));
                Assert.IsTrue(rules.TryCommit(shift, rules.Preview(shift, empty), null));
                Assert.IsFalse(service.Current.firstHaulComplete);
                rules.Clear();
                rules.Sweep(164, 152, 572, 152);
                Assert.IsTrue(rules.FinishedFirstRoute);
                string busy = Path.Combine(directory, "slot.tmp");
                File.WriteAllText(busy, "busy");
                Assert.IsFalse(rules.TryCommit(shift, rules.Preview(shift, empty), service));
                Assert.IsFalse(service.Current.firstHaulComplete);
                Assert.AreEqual(0, service.Current.shifts[0].actionId);
                File.Delete(busy);
                Assert.IsTrue(rules.TryCommit(shift, rules.Preview(shift, empty), service));
                Assert.IsTrue(service.Current.firstHaulComplete);
                Assert.IsTrue(service.SaveShift(shift));
                Assert.IsTrue(service.ApplySettings(service.Current.settings));
                var reopened = new SaveService(directory);
                Assert.IsTrue(reopened.LoadProfile(), reopened.Error);
                Assert.IsTrue(reopened.Current.firstHaulComplete);
                rules.Clear();
                rules.Sweep(572, 152, 164, 152);
                Assert.IsTrue(rules.TryCommit(shift, rules.Preview(shift, empty), reopened));
                Assert.AreEqual(12, reopened.Current.shifts[0].earnings);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyFirstHaulDependsOnSavedAction(bool completed)
        {
            var directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                if (completed)
                {
                    rules.Sweep(164, 152, 572, 152);
                    shift = rules.Resolve(shift, rules.Preview(shift, System.Array.Empty<int>()));
                }
                var profile = new PlayerProfile
                {
                    version = 4,
                    sequence = 1,
                    savedUtc = System.DateTime.UtcNow.ToString("O"),
                    shifts = new[] { shift }
                };
                string legacy = JsonUtility.ToJson(profile, true).Replace("\r\n", "\n")
                    .Replace(",\n    \"firstHaulComplete\": false", "");
                Assert.IsFalse(legacy.Contains("firstHaulComplete"));
                File.WriteAllText(Path.Combine(directory, "slot.json"), legacy);
                var service = new SaveService(directory);
                Assert.IsTrue(service.LoadProfile(), service.Error);
                Assert.AreEqual(completed, service.Current.firstHaulComplete);
                Assert.AreEqual(shift.earnings, service.Current.shifts[0].earnings);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void RestartTutorialResetsOnlyShiftAndGuideAfterSuccessfulWrite()
        {
            var directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                var service = new SaveService(directory);
                var settings = GamePreferences.Default;
                settings.music = 0;
                settings.highContrast = true;
                Assert.IsTrue(service.ApplySettings(settings));
                Assert.IsTrue(service.SaveVoyage(new VoyageProgress { voyageId = 42, step = 1, night = 1 }));
                rules.Sweep(164, 152, 572, 152);
                Assert.IsTrue(rules.TryCommit(shift, rules.Preview(shift, System.Array.Empty<int>()), service));
                Assert.IsFalse(service.RestartTutorial(service.Current.shifts[0]));
                string busy = Path.Combine(directory, "slot.tmp");
                File.WriteAllText(busy, "busy");
                Assert.IsFalse(service.RestartTutorial(shift));
                Assert.IsTrue(service.Current.firstHaulComplete);
                Assert.AreEqual(13, service.Current.shifts[0].earnings);
                File.Delete(busy);
                Assert.IsTrue(service.RestartTutorial(shift), service.Error);
                var reopened = new SaveService(directory);
                Assert.IsTrue(reopened.LoadProfile(), reopened.Error);
                Assert.IsFalse(reopened.Current.firstHaulComplete);
                Assert.AreEqual(0, reopened.Current.shifts[0].actionId);
                Assert.AreEqual(0, reopened.Current.shifts[0].earnings);
                Assert.AreEqual(settings, reopened.Current.settings);
                Assert.AreEqual(42, reopened.Current.progress[0].voyageId);
                rules.Clear();
                rules.Sweep(572, 152, 164, 152);
                Assert.IsFalse(rules.TryCommit(shift, rules.Preview(shift, System.Array.Empty<int>()), reopened));
                rules.Clear();
                rules.Sweep(164, 152, 572, 152);
                Assert.IsTrue(rules.TryCommit(shift, rules.Preview(shift, System.Array.Empty<int>()), reopened));
                Assert.IsTrue(reopened.Current.firstHaulComplete);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [TestCase(0, 500, 0, 36)]
        [TestCase(35, 500, 0, 1)]
        [TestCase(36, 17, 0, 0)]
        [TestCase(37, 17, 1, 0)]
        [TestCase(60, 17, 24, 0)]
        [TestCase(86, 0, 50, 0)]
        public void OnlyTodaysEarningsCanPayQuota(int earned, int wallet, int income, int missing)
        {
            shift.earnings = earned;
            shift.wallet = wallet;
            shift.actionId = earned == 0 ? 0 : 4;
            shift.delivered = earned == 0 ? 0 : 16;
            var review = shift.NextReport(ReportCommand.Open);
            Assert.AreEqual(income, review.NetIncome);
            Assert.AreEqual(missing, review.Shortfall);
            Assert.AreEqual(wallet, review.wallet);
            Assert.AreEqual(JsonUtility.ToJson(shift), JsonUtility.ToJson(review.NextReport(ReportCommand.Cancel)));
            Assert.IsNull(rules.Resolve(review, default));
            var paid = review.NextReport(ReportCommand.Pay);
            if (missing > 0)
            {
                Assert.IsNull(paid);
                var executed = review.NextReport(ReportCommand.Surrender);
                Assert.IsTrue(executed.IsExecuted);
                Assert.AreEqual(wallet, executed.wallet);
                Assert.IsNull(executed.NextReport(ReportCommand.Cancel));
                return;
            }
            Assert.IsNull(review.NextReport(ReportCommand.Surrender));
            Assert.AreEqual(wallet + income, paid.wallet);
            Assert.AreEqual(wallet, paid.OpeningBalance);
            Assert.IsNull(paid.NextReport(ReportCommand.Pay));
            Assert.IsNull(paid.NextReport(ReportCommand.Open));
        }

        [TestCase(23, ReportStage.Review)]
        [TestCase(22, ReportStage.Executed)]
        public void FinalHaulCountsBeforeVerdict(int before, ReportStage stage)
        {
            shift.earnings = before;
            shift.delivered = 8;
            shift.actionId = 4;
            rules.Sweep(164, 152, 572, 152);
            var next = rules.Resolve(shift, rules.Preview(shift, System.Array.Empty<int>()));
            Assert.AreEqual(stage, next.report);
            Assert.AreEqual(before + 13, next.earnings);
            Assert.IsTrue(next.IsValid());
            Assert.IsNull(rules.Resolve(next, default));
        }

        [Test]
        public void RestoreOldSaveAndSettleExactlyOnce()
        {
            var directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                shift.actionId = 4;
                shift.earnings = 60;
                shift.delivered = 16;
                var old = new PlayerProfile { version = 5, sequence = 21, savedUtc = System.DateTime.UtcNow.ToString("O"),
                    shifts = new[] { shift }, firstHaulComplete = true };
                var json = JsonUtility.ToJson(old, true).Replace("\r\n", "\n")
                    .Replace(",\n            \"wallet\": 0,\n            \"report\": 0", "");
                Assert.IsFalse(json.Contains("wallet"));
                File.WriteAllText(Path.Combine(directory, "slot.json"), json);
                var service = new SaveService(directory);
                Assert.IsTrue(service.LoadProfile(), service.Error);
                Assert.IsTrue(service.TryReport(ReportCommand.Open, 21));
                var reopened = new SaveService(directory);
                Assert.IsTrue(reopened.LoadProfile(), reopened.Error);
                Assert.AreEqual(ReportStage.Review, reopened.Current.shifts[0].report);
                Assert.IsFalse(reopened.TryReport(ReportCommand.Pay, 21));
                string busy = Path.Combine(directory, "slot.tmp");
                File.WriteAllText(busy, "busy");
                Assert.IsFalse(reopened.TryReport(ReportCommand.Pay, 22));
                Assert.AreEqual(0, reopened.Current.shifts[0].wallet);
                File.Delete(busy);
                Assert.IsTrue(reopened.TryReport(ReportCommand.Pay, 22));
                Assert.IsFalse(service.TryReport(ReportCommand.Pay, 22));
                var final = new SaveService(directory);
                Assert.IsTrue(final.LoadProfile(), final.Error);
                Assert.IsFalse(final.TryReport(ReportCommand.Pay, 23));
                rules.Sweep(164, 152, 572, 152);
                Assert.IsFalse(rules.TryCommit(shift, rules.Preview(shift, System.Array.Empty<int>()), final));
                Assert.AreEqual(24, final.Current.shifts[0].wallet);
                Assert.AreEqual(4, final.Current.shifts[0].actionId);
                Assert.AreEqual(ReportStage.Settled, final.Current.shifts[0].report);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void FirstDayTeachesOrderAndPair()
        {
            rules.Sweep(164, 152, 572, 152);
            var result = rules.Preview(shift, System.Array.Empty<int>());
            Assert.AreEqual(10, result.principal);
            Assert.AreEqual(3, result.allowance);
            Assert.AreEqual(13, result.Pay);
            rules.Clear();
            rules.Sweep(572, 152, 164, 152);
            Assert.AreEqual(12, rules.Preview(shift, System.Array.Empty<int>()).Pay);
        }

        [Test]
        public void EachDayOnlySpawnsUnlockedSouls()
        {
            int[] first = { 1, 2, 3, 1, 2, 4, 3, 4, 5, 5, 6, 7 };
            for (int day = 1; day <= 7; day++)
            {
                var seen = new bool[12];
                for (int seed = 1; seed <= 50; seed++)
                {
                    var board = rules.StartDay(seed, day);
                    for (int n = 0; n <= 5; n++)
                    {
                        foreach (int id in board.souls)
                        {
                            Assert.LessOrEqual(first[id], day);
                            seen[id] = true;
                        }
                        if (n == 5) break;
                        rules.Clear();
                        rules.Sweep(164, 152, 572, 152);
                        board = rules.Resolve(board, rules.Preview(board, System.Array.Empty<int>()));
                    }
                }
                for (int i = 0; i < seen.Length; i++) Assert.AreEqual(first[i] <= day, seen[i]);
            }
        }

        [Test]
        public void RestoreKeepsProgressAndReplacesLockedSpirits()
        {
            var old = rules.StartComparison();
            old.day = 1;
            old.earnings = 19;
            old.actionId = 1;
            old.delivered = 4;
            var board = rules.RestoreBoard(old);
            Assert.AreEqual(19, board.earnings);
            Assert.AreEqual(1, board.actionId);
            Assert.AreEqual(4, board.delivered);
            Assert.AreEqual(9, old.souls[3]);
            foreach (var id in board.souls) Assert.IsTrue(id == 0 || id == 3);
            Assert.AreEqual(JsonUtility.ToJson(board), JsonUtility.ToJson(rules.RestoreBoard(board)));
        }

        [Test]
        public void FailureOnlyAfterFinalAction()
        {
            shift.earnings = 35;
            shift.actionId = 4;
            Assert.IsFalse(shift.IsExecuted);
            shift.actionId++;
            Assert.IsTrue(shift.IsExecuted);
            shift.earnings++;
            Assert.IsFalse(shift.IsExecuted);
        }

        [Test]
        public void PromotionHasHardLimit()
        {
            Assert.AreEqual(6,ShiftProgress.SlotsForPromotions(3));
            Assert.AreEqual(6,ShiftProgress.SlotsForPromotions(int.MaxValue));
            int[] slots = { 4, 4, 5, 5, 6, 6, 6, 6 };
            for (int i = 0; i < slots.Length; i++)
                Assert.AreEqual(slots[i], ShiftProgress.SlotsForDay(i + 1));
        }

        [Test]
        public void EndingWithFlowerAddsOneMoreCoin()
        {
            shift = rules.StartComparison();
            rules.Sweep(708, 152, 1116, 152);
            Assert.AreEqual(17, rules.Preview(shift, System.Array.Empty<int>()).Pay);
            Assert.AreEqual(0, rules.GetAllowance(0));
            rules.Clear();
            rules.Sweep(1116, 152, 708, 152);
            Assert.AreEqual(18, rules.Preview(shift, System.Array.Empty<int>()).Pay);
            Assert.AreEqual(1, rules.GetAllowance(3));
        }

        [Test]
        public void OnlyConfirmedInputNotifiesView()
        {
            int calls = 0;
            rules.Committed += (state, haul) => calls++;
            Assert.IsFalse(rules.TryCommit(shift, default, null));
            Assert.AreEqual(0, calls);
            rules.Sweep(164,152,572,152);
            var result = rules.Preview(shift,System.Array.Empty<int>());
            Assert.IsTrue(rules.TryCommit(shift, result, null));
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void SheetMatchesAllCells()
        {
            var atlas = Resources.Load<Texture2D>("FirstShift/Signs");
            Assert.AreEqual(288, atlas.width);
            Assert.AreEqual(72, atlas.height);
            Assert.AreEqual(FilterMode.Point, atlas.filterMode);
            Assert.AreEqual(1, atlas.mipmapCount);
        }

        [TestCase(0, 19)]
        [TestCase(1, 21)]
        [TestCase(4, 28)]
        [TestCase(5, 30)]
        [TestCase(6, 32)]
        public void FirstHandPaysOnce(int n, int pay)
        {
            shift = rules.StartComparison();
            int[] charms = { 1, 11, 6, 7, 8, 21 };
            System.Array.Resize(ref charms, n);
            rules.Sweep(164, 152, 572, 152);
            rules.Sweep(572, 152, 164, 152);
            var result = rules.Preview(shift, charms);
            Assert.AreEqual(4, rules.Count);
            Assert.AreEqual(15, result.principal);
            Assert.AreEqual(4, result.allowance);
            Assert.AreEqual(pay, result.Pay);
            var next = rules.Resolve(shift, result);
            Assert.AreEqual(0, shift.earnings);
            Assert.AreEqual(pay, next.earnings);
            Assert.AreEqual(1, next.actionId);
            Assert.AreEqual(4, next.delivered);
        }

        [Test]
        public void OrderAndEmptyInput()
        {
            Assert.IsNull(rules.Resolve(shift, default));
            rules.Sweep(572, 152, 300, 152);
            rules.Sweep(300, 152, 572, 152);
            Assert.AreEqual(3, rules.Count);
            for (int i = 0; i < 3; i++) Assert.AreEqual(3 - i, rules[i]);
            rules.Clear();
            Assert.IsFalse(rules.Sweep(43, 99, 57, 405));
        }

        [Test]
        public void ReopenRestoresBoardAndPreventsSixthHaul()
        {
            var directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                var legacy = JsonUtility.ToJson(new PlayerProfile { version = 3, sequence = 1, savedUtc = System.DateTime.UtcNow.ToString("O") }, true);
                legacy = legacy.Substring(0, legacy.LastIndexOf(",\n    \"shifts\":", System.StringComparison.Ordinal)) + "\n}";
                File.WriteAllText(Path.Combine(directory, "slot.json"), legacy);
                var service = new SaveService(directory);
                Assert.IsTrue(service.LoadProfile(), service.Error);
                Assert.AreEqual(PlayerProfile.CurrentVersion, service.Current.version);
                rules.Sweep(164, 152, 572, 152);
                for (int i = 1; i <= 5; i++)
                {
                    shift = rules.Resolve(shift, rules.Preview(shift, System.Array.Empty<int>()));
                    Assert.IsTrue(service.SaveShift(shift), service.Error);
                    var next = new SaveService(directory);
                    Assert.IsTrue(next.LoadProfile(), next.Error);
                    Assert.AreEqual(JsonUtility.ToJson(shift), JsonUtility.ToJson(next.Current.shifts[0]));
                }
                Assert.IsNull(rules.Resolve(shift, default));
                shift.souls[3] = 12;
                Assert.IsFalse(service.SaveShift(shift));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
