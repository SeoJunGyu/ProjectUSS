using System.IO;
using AfterRiver.Practice;
using AfterRiver.Saves;
using NUnit.Framework;
using UnityEngine;

namespace AfterRiver.Tests
{
    public sealed class PracticeTests
    {
        private PracticeRules rules;
        private VoyageProgress state;

        private static string Read(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, "AfterRiver", "Data", name + ".json"));

        [SetUp]
        public void StartNewRun()
        {
            rules = new PracticeRules(Read("Boards"), Read("Items"), Read("RunRules"), Read("Prologue"), Read("Nights"));
            state = PracticeRules.StartNewRun(1);
        }

        private void Act(VoyageCommand command)
        {
            Assert.IsTrue(rules.TryExecute(state, command, out var next), command.ToString());
            state = next;
        }

        [Test]
        public void DialogueAndForcedPractice()
        {
            Act(VoyageCommand.Next);
            Assert.AreEqual(2, state.step);
            Act(VoyageCommand.Next);
            Act(VoyageCommand.Next);
            Assert.AreEqual(4, state.step);
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Skip, out _));
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Recover, out _));
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Right, out _));
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Lower, out _));
            Act(VoyageCommand.Center);
            Act(VoyageCommand.Lower);
            Assert.AreEqual(24, PracticeRules.Amount(state));
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Lower, out _));
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Left, out _));
        }

        private void ReachBells()
        {
            Act(VoyageCommand.Skip);
            Act(VoyageCommand.Left);
            Assert.AreEqual(24, PracticeRules.Amount(rules.Preview(state)));
            Assert.AreEqual(0, state.basePrice);
            Act(VoyageCommand.Lower);
            Assert.AreEqual(16, state.basePrice);
            Assert.AreEqual(2, state.mass);
            Act(VoyageCommand.Center);
            Act(VoyageCommand.Lower);
            Assert.AreEqual(54, state.basePrice);
            Assert.AreEqual(5, state.mass);
            Assert.AreEqual(81, PracticeRules.Amount(state));
        }

        [TestCase(VoyageCommand.Recover, 81)]
        [TestCase(VoyageCommand.Right, 108)]
        [TestCase(VoyageCommand.Center, 135)]
        public void PracticeDoesNotPayFare(VoyageCommand choice, int expected)
        {
            ReachBells();
            Act(choice);
            if (choice != VoyageCommand.Recover)
            {
                Act(VoyageCommand.Lower);
                Assert.AreEqual(7, state.mass);
            }

            Assert.AreEqual(7, state.step);
            Assert.AreEqual(expected, PracticeRules.Amount(state));
            Assert.IsFalse(rules.TryExecute(state, VoyageCommand.Recover, out _));
            Act(VoyageCommand.Next);
            Assert.AreEqual(8, state.step);
            Assert.AreEqual(0, PracticeRules.Amount(state));
            Assert.AreEqual(0, state.mass);
            Assert.AreEqual(290, rules.FirstNight.fare);
            Assert.AreEqual(4, rules.Rules.attemptsPerNight);
            Act(VoyageCommand.Replay);
            Assert.AreEqual(4, state.step);
        }

        [Test]
        public void SaveAtEveryChoice()
        {
            string path = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                foreach (var command in new[] { VoyageCommand.Next, VoyageCommand.Skip, VoyageCommand.Left,
                    VoyageCommand.Lower, VoyageCommand.Center, VoyageCommand.Lower, VoyageCommand.Right })
                {
                    Act(command);
                    var save = new SaveService(path);
                    Assert.IsTrue(save.SaveVoyage(state), save.Error);
                    var reopened = new SaveService(path);
                    Assert.IsTrue(reopened.LoadProfile(), reopened.Error);
                    Assert.AreEqual(state, reopened.Current.progress[0]);
                }
                Act(VoyageCommand.Lower);
                Assert.AreEqual(108, PracticeRules.Amount(state));
            }
            finally
            {
                File.Delete(Path.Combine(path, "slot.json"));
                File.Delete(Path.Combine(path, "slot.bak"));
                Directory.Delete(path);
            }
        }
    }
}
