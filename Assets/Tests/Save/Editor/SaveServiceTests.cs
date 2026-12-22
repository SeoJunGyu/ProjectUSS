using System;
using System.IO;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class SaveServiceTests
    {
        private string root;
        private string slot;
        private SaveService service;

        [SetUp]
        public void CreateProfile()
        {
            root = Path.Combine(Application.temporaryCachePath, "SaveTests", Guid.NewGuid().ToString("N"));
            slot = Path.Combine(root, "slot.json");
            service = new SaveService(root);
        }

        [TearDown]
        public void RemoveTestFiles()
        {
            if (!Directory.Exists(root))
            {
                return;
            }

            foreach (string name in new[] { "slot.json", "slot.tmp", "slot.bak" })
            {
                File.Delete(Path.Combine(root, name));
            }
            foreach (var archive in Directory.GetFiles(root, "preserved-practice-*.json"))
                File.Delete(archive);
            Directory.Delete(root);
        }

        [Test]
        public void EmptyFolderDoesNotCreateSave()
        {
            Assert.IsTrue(service.LoadProfile());
            Assert.IsFalse(File.Exists(slot));
            Assert.IsFalse(service.Current.HasVoyage);
            Assert.AreEqual(80, service.Current.settings.master);
            Assert.AreEqual(0, service.Current.sequence);
        }

        [TestCase(-5)]
        [TestCase(105)]
        [TestCase(17)]
        public void RejectInvalidGain(int level)
        {
            GamePreferences settings = GamePreferences.Default;
            settings.music = level;
            Assert.IsFalse(service.ApplySettings(settings));
            Assert.IsFalse(File.Exists(slot));
        }

        [TestCase(ColorVisionMode.Standard)]
        [TestCase(ColorVisionMode.Protan)]
        [TestCase(ColorVisionMode.Deutan)]
        [TestCase(ColorVisionMode.Tritan)]
        public void RestoreDisplayTabAndContrast(ColorVisionMode mode)
        {
            GamePreferences settings = GamePreferences.Default;
            settings.colorVision = mode;
            settings.highContrast = true;
            settings.lastTab = 0;
            Assert.IsTrue(service.ApplySettings(settings), service.Error);
            var next = new SaveService(root);
            Assert.IsTrue(next.LoadProfile(), next.Error);
            Assert.AreEqual(settings, next.Current.settings);
        }

        [Test]
        public void OpenOldColorTabOnDisplayWithoutChangingFile()
        {
            var old = new PlayerProfile { version = 2, sequence = 3, savedUtc = DateTime.UtcNow.ToString("O") };
            old.settings.lastTab = 3;
            old.settings.colorVision = ColorVisionMode.Protan;
            string original = JsonUtility.ToJson(old, true);
            Directory.CreateDirectory(root);
            File.WriteAllText(slot, original);
            Assert.IsTrue(service.LoadProfile(), service.Error);
            Assert.AreEqual(0, service.Current.settings.lastTab);
            Assert.AreEqual(ColorVisionMode.Protan, service.Current.settings.colorVision);
            Assert.AreEqual(original, File.ReadAllText(slot));
            Assert.IsFalse(service.ApplySettings(old.settings));
            Assert.IsTrue(service.ApplySettings(service.Current.settings));
            Assert.AreEqual(original, File.ReadAllText(Path.Combine(root, "slot.bak")));
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void RejectInvalidColorMode(int index)
        {
            var settings = GamePreferences.Default;
            settings.colorVision = (ColorVisionMode)index;
            Assert.IsFalse(service.ApplySettings(settings));
            Assert.IsFalse(File.Exists(slot));
        }

        [Test]
        public void UpgradeLegacySlotOnlyAfterApply()
        {
            var previous = new PlayerProfile
            {
                version = 1,
                sequence = 8,
                savedUtc = DateTime.UtcNow.ToString("O"),
                record = new VoyageRecord { clears = 2, memoryMask = 3 },
                progress = new[] { new VoyageProgress { voyageId = 9, actionId = 12, step = 1, night = 2 } }
            };
            previous.settings.master = 15;
            previous.settings.lastTab = 2;
            string legacy = JsonUtility.ToJson(previous, true).Replace("\r\n", "\n")
                .Replace(",\n        \"colorVision\": 0", "");
            StringAssert.DoesNotContain("colorVision", legacy);
            Directory.CreateDirectory(root);
            File.WriteAllText(slot, legacy);
            Assert.IsTrue(service.LoadProfile(), service.Error);
            Assert.AreEqual(legacy, File.ReadAllText(slot));
            Assert.AreEqual(previous.settings, service.Current.settings);
            var settings = service.Current.settings;
            settings.colorVision = ColorVisionMode.Deutan;
            Assert.IsTrue(service.ApplySettings(settings), service.Error);
            Assert.AreEqual(legacy, File.ReadAllText(Path.Combine(root, "slot.bak")));
            Assert.IsTrue(service.LoadProfile(), service.Error);
            Assert.AreEqual(PlayerProfile.CurrentVersion, service.Current.version);
            Assert.AreEqual(9, service.Current.sequence);
            Assert.AreEqual(12, service.Current.progress[0].actionId);
            Assert.AreEqual(3, service.Current.record.memoryMask);
            Assert.AreEqual(settings, service.Current.settings);
        }

        [Test]
        public void ApplyOnceThenLoadWithoutVoyage()
        {
            GamePreferences settings = GamePreferences.Default;
            settings.highContrast = true;
            settings.master = 35;
            settings.effects = 0;
            settings.enterConfirm = false;
            Assert.IsTrue(service.ApplySettings(settings), service.Error);
            var next = new SaveService(root);
            Assert.IsTrue(next.LoadProfile(), next.Error);
            Assert.AreEqual(settings, next.Current.settings);
            Assert.AreEqual(1, next.Current.sequence);
            Assert.IsFalse(next.Current.HasVoyage);
            Assert.IsFalse(File.Exists(Path.Combine(root, "slot.tmp")));
        }

        [Test]
        public void KeepProgressAndBackUpPreviousVersion()
        {
            var previous = new PlayerProfile
            {
                sequence = 4,
                savedUtc = DateTime.UtcNow.ToString("O"),
                record = new VoyageRecord { clears = 3, memoryMask = 5 },
                progress = new[] { new VoyageProgress { voyageId = 4, step = 2, night = 1, actionId = 37 } }
            };
            Directory.CreateDirectory(root);
            string original = JsonUtility.ToJson(previous, true);
            File.WriteAllText(slot, original);
            Assert.IsTrue(service.ApplySettings(GamePreferences.Default), service.Error);
            Assert.IsTrue(service.LoadProfile());
            Assert.AreEqual(5, service.Current.sequence);
            Assert.AreEqual(37, service.Current.progress[0].actionId);
            Assert.AreEqual(5, service.Current.record.memoryMask);
            Assert.AreEqual(original, File.ReadAllText(Path.Combine(root, "slot.bak")));
            Assert.IsTrue(service.ApplySettings(GamePreferences.Default));
            Assert.AreEqual(6, service.Current.sequence);
        }

        [Test]
        public void LoadPrePracticeVoyage()
        {
            var old = new PlayerProfile
            {
                version = 2, sequence = 5, savedUtc = DateTime.UtcNow.ToString("O"),
                progress = new[] { new VoyageProgress { voyageId = 1, step = 1, night = 1 } }
            };
            string previous = JsonUtility.ToJson(old, true).Replace("\r\n", "\n");
            int start = previous.IndexOf(",\n            \"selectedColumn\"", StringComparison.Ordinal);
            int end = previous.IndexOf("\n        }", start, StringComparison.Ordinal);
            previous = previous.Remove(start, end - start);
            Directory.CreateDirectory(root);
            File.WriteAllText(slot, previous);
            Assert.IsTrue(service.LoadProfile(), service.Error);
            Assert.AreEqual(-1, service.Current.progress[0].selectedColumn);
            Assert.AreEqual(previous, File.ReadAllText(slot));
        }

        [Test]
        public void RefuseOverwriteOnWriteFailure()
        {
            Assert.IsTrue(service.ApplySettings(GamePreferences.Default));
            string previous = File.ReadAllText(slot);
            string busy = Path.Combine(root, "slot.tmp");
            File.WriteAllText(busy, "busy");
            var draft = service.Current.settings;
            draft.master = 35;
            Assert.IsFalse(service.ApplySettings(draft));
            Assert.AreEqual(80, service.Current.settings.master);
            Assert.AreEqual(1, service.Current.sequence);
            Assert.AreEqual(previous, File.ReadAllText(slot));
            Assert.AreEqual("busy", File.ReadAllText(busy));
            File.Delete(busy);
            Assert.IsTrue(service.ApplySettings(draft));
        }

        [TestCase("{}")]
        [TestCase("not-json")]
        [TestCase("{\"version\":999}")]
        public void KeepUnreadableData(string text)
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(slot, text);
            Assert.IsFalse(service.LoadProfile());
            Assert.IsFalse(service.ApplySettings(GamePreferences.Default));
            Assert.AreEqual(text, File.ReadAllText(slot));
        }

        [Test]
        public void RejectExternalChanges()
        {
            Assert.IsTrue(service.ApplySettings(GamePreferences.Default));
            File.WriteAllText(slot, "changed");
            Assert.IsFalse(service.ApplySettings(GamePreferences.Default));
            Assert.AreEqual("changed", File.ReadAllText(slot));
        }
    }
}
