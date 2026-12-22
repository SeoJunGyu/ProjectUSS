using System;
using System.IO;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class RecoveryTests
    {
        private string root, slot, backup, temp;
        private SaveService saves;
        private string original;

        [SetUp]
        public void CreateTemporaryRecord()
        {
            root = Path.Combine(Application.temporaryCachePath, "RecoveryTests", Guid.NewGuid().ToString("N"));
            slot = Path.Combine(root, "slot.json");
            backup = Path.Combine(root, "slot.bak");
            temp = Path.Combine(root, "slot.tmp");
            saves = new SaveService(root);
            Assert.IsTrue(saves.ApplySettings(GamePreferences.Default));
            original = File.ReadAllText(slot);
            Assert.IsTrue(saves.SaveShift(new ShiftProgress { randomState = 71, runId = 53 }));
        }

        [TearDown]
        public void RemoveTestRecord()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void KeepTimestampThroughFailureAndReplaceOnRestore()
        {
            Assert.AreEqual(SaveService.SavedAt(saves.Current), saves.LastSave);
            string before = saves.LastSave;
            File.WriteAllText(temp, "busy");
            Assert.IsFalse(saves.SaveNow(saves.Current.sequence));
            Assert.AreEqual(before, saves.LastSave);
            File.Delete(temp);
            Assert.IsTrue(saves.Restore(saves.Preview(SaveSource.Backup)));
            Assert.AreEqual(SaveService.SavedAt(saves.Current), saves.LastSave);
            Assert.IsTrue(saves.LoadProfile());
            Assert.AreEqual(SaveService.SavedAt(saves.Current), saves.LastSave);
        }

        [Test]
        public void KeepOtherSlotsAndReuseFirstGap()
        {
            var records = new SaveSlots(root);
            Assert.AreSame(records[1], records.FirstEmpty());
            var day = new ShiftProgress { runId = 21, randomState = 31 };
            Assert.IsTrue(records[1].BeginShift(day, GamePreferences.Default, true));
            Assert.IsTrue(records[1].SaveNow(1));
            day.runId++;
            Assert.IsTrue(records[2].BeginShift(day, GamePreferences.Default, false));
            Assert.IsNull(records.FirstEmpty());
            Assert.IsFalse(records[1].DeleteShift(1));
            Assert.IsTrue(records[1].DeleteShift(2));
            var after = new SaveSlots(root);
            Assert.AreSame(after[1], after.FirstEmpty());
            Assert.AreEqual(53, after[0].Current.shifts[0].runId);
            Assert.AreEqual(22, after[2].Current.shifts[0].runId);
            Assert.IsFalse(after[1].HasBackup);
            Assert.IsTrue(after[1].Current.firstHaulComplete);
            Assert.AreEqual(after[0].TransferFolder, after[2].TransferFolder);
        }

        [Test]
        public void SkipDamagedSlotsAndShareExports()
        {
            Assert.IsTrue(saves.Export(out var name));
            File.WriteAllText(slot, "damaged");
            var records = new SaveSlots(root);
            Assert.AreSame(records[1], records.FirstEmpty());
            Assert.IsTrue(records[1].Restore(records[1].Preview(SaveSource.Transfer, name)));
            Assert.AreSame(records[1], records.Latest());
            Assert.AreEqual("damaged", File.ReadAllText(slot));
            Assert.AreSame(records[2], records.FirstEmpty());
        }

        [Test]
        public void KeepDamagedOriginalAndHealthyBackup()
        {
            File.WriteAllText(slot, "broken");
            Assert.IsFalse(saves.LoadProfile());
            Assert.IsFalse(saves.ApplySettings(GamePreferences.Default));
            var candidate = saves.Preview(SaveSource.Backup);
            Assert.AreEqual("broken", File.ReadAllText(slot));
            Assert.IsTrue(saves.Restore(candidate));
            Assert.AreEqual(original, File.ReadAllText(backup));
            Assert.AreEqual("broken", File.ReadAllText(Directory.GetFiles(root, "preserved-damaged-*")[0]));
            Assert.IsTrue(saves.LoadProfile());
            Assert.IsFalse(saves.Current.HasShift);
        }

        [Test]
        public void BothCorruptRequireVerifiedImport()
        {
            Assert.IsTrue(saves.Export(out string name));
            File.WriteAllText(slot, "broken");
            File.WriteAllText(backup, "bad");
            Assert.IsFalse(saves.LoadProfile());
            Assert.IsNull(saves.Preview(SaveSource.Backup));
            Assert.IsTrue(saves.Restore(saves.Preview(SaveSource.Transfer, name)));
            Assert.AreEqual("bad", File.ReadAllText(backup));
            Assert.IsTrue(saves.SaveNow(3));
            Assert.AreEqual("bad", File.ReadAllText(Directory.GetFiles(root, "preserved-backup-*")[0]));
            Assert.IsNotNull(saves.Preview(SaveSource.Backup));
        }

        [Test]
        public void RefuseFutureVersionEvenWithValidBackup()
        {
            string future = File.ReadAllText(slot).Replace("\"version\": 13", "\"version\": 999");
            File.WriteAllText(slot, future);
            Assert.IsFalse(saves.LoadProfile());
            Assert.IsTrue(saves.IsFuture);
            Assert.IsNull(saves.Preview(SaveSource.Backup));
            Assert.IsFalse(saves.SaveNow(0));
            Assert.AreEqual(future, File.ReadAllText(slot));
        }

        [Test]
        public void LegacyWeekSurvivesVersionUpgrade()
        {
            var legacy = File.ReadAllText(slot).Replace("\r\n", "\n").Replace("\"version\": 13", "\"version\": 12")
                .Replace(",\n            \"longRun\": false,\n            \"offered\": 0", "");
            Assert.IsFalse(legacy.Contains("longRun"));
            File.WriteAllText(slot, legacy);
            Assert.IsTrue(saves.LoadProfile());
            Assert.AreEqual(7, saves.Current.shifts[0].LastDay);
            Assert.AreEqual(180, saves.Current.shifts[0].Due(7));
            Assert.AreEqual(legacy, File.ReadAllText(slot));
            Assert.IsTrue(saves.SaveNow(saves.Current.sequence));
            Assert.AreEqual(legacy, File.ReadAllText(backup));
            Assert.IsTrue(saves.LoadProfile());
            Assert.AreEqual(7, saves.Current.shifts[0].LastDay);
        }

        [Test]
        public void MigratePreviousShiftOnlyOnCommit()
        {
            var legacy = File.ReadAllText(slot).Replace("\r\n", "\n").Replace("\"version\": 13", "\"version\": 11")
                .Replace(",\n            \"runId\": 53", "");
            File.WriteAllText(slot, legacy);
            Assert.IsTrue(saves.LoadProfile());
            Assert.AreEqual(71, saves.Current.shifts[0].runId);
            Assert.AreEqual(legacy, File.ReadAllText(slot));
            Assert.IsTrue(saves.SaveNow(2));
            Assert.AreEqual(legacy, File.ReadAllText(backup));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConfirmInterruptedOrKeepOriginal(bool useTemp)
        {
            string interrupted = File.ReadAllText(slot);
            File.WriteAllText(temp, interrupted);
            File.WriteAllText(slot, original);
            Assert.IsFalse(saves.LoadProfile());
            Assert.IsFalse(saves.SaveNow(1));
            var candidate = saves.Preview(useTemp ? SaveSource.Interrupted : SaveSource.Main);
            Assert.AreEqual(original, File.ReadAllText(slot));
            Assert.IsTrue(saves.Restore(candidate));
            Assert.IsFalse(saves.HasPending);
            Assert.AreEqual(interrupted, File.ReadAllText(Directory.GetFiles(root, "preserved-pending-*")[0]));
            Assert.IsTrue(saves.LoadProfile());
            Assert.AreEqual(useTemp, saves.Current.HasShift);
        }

        [Test]
        public void MissingMainAndIncompleteDraft()
        {
            File.Delete(slot);
            File.WriteAllText(temp, "{");
            Assert.IsFalse(saves.LoadProfile());
            Assert.IsNull(saves.Preview(SaveSource.Interrupted));
            Assert.IsTrue(saves.Restore(saves.Preview(SaveSource.Backup)));
            Assert.AreEqual(original, File.ReadAllText(backup));
            Assert.IsTrue(saves.LoadProfile());
        }

        [Test]
        public void CancelAndRejectChangedTransfer()
        {
            string current = File.ReadAllText(slot);
            Assert.IsTrue(saves.Export(out string name));
            var preview = saves.Preview(SaveSource.Transfer, name);
            Assert.IsNotNull(preview);
            Assert.IsNull(saves.Preview(SaveSource.Transfer, "../slot.json"));
            File.WriteAllText(Path.Combine(saves.TransferFolder, name), original);
            Assert.IsFalse(saves.Restore(preview));
            Assert.AreEqual(current, File.ReadAllText(slot));
            Assert.AreEqual(original, File.ReadAllText(backup));
        }

        [Test]
        public void DoNotApplyOutdatedPreviewOrRepeatManualSave()
        {
            var first = saves.Preview(SaveSource.Backup);
            File.WriteAllText(temp, "busy");
            Assert.IsFalse(saves.SaveNow(2));
            Assert.AreEqual(2, saves.Current.sequence);
            File.Delete(temp);
            Assert.IsTrue(saves.SaveNow(2));
            Assert.IsFalse(saves.SaveNow(2));
            Assert.IsFalse(saves.Restore(first));
            Assert.AreEqual(3, saves.Current.sequence);
        }

        [Test]
        public void TransferCannotMutatePreviewOrChangeSource()
        {
            Assert.IsTrue(saves.Export(out var name));
            var path = Path.Combine(saves.TransferFolder, name);
            string bytes = File.ReadAllText(slot);
            Assert.AreEqual(bytes, File.ReadAllText(path));
            var preview = saves.Preview(SaveSource.Transfer, name);
            preview.Profile.shifts[0].wallet = 999;
            Assert.IsTrue(saves.Restore(preview));
            Assert.AreEqual(0, saves.Current.shifts[0].wallet);
            Assert.AreEqual(bytes, File.ReadAllText(path));
            Assert.AreEqual(bytes, File.ReadAllText(backup));
        }
    }
}