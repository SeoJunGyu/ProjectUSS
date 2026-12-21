#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private string Read(string name) => GameObject.Find(name).GetComponent<Text>().text;

        private IEnumerator LowerOnce()
        {
            yield return Click("Lower");
            yield return new WaitForSecondsRealtime(0.86f);
        }

        private IEnumerator ToLastRow()
        {
            yield return Click("Slot1");
            yield return LowerOnce();
            Check(Read("total") == "24냥", "Coins");
            yield return Click("Slot2");
            yield return LowerOnce();
            Check(Read("total") == "81냥" && Read("weight") == "5 / 7", "Hairpin");
        }

        private IEnumerator CheckVoyage(string stage)
        {
            yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(0.42f);
            if (stage == "start" || stage == "quick" || stage == "mouse")
            {
                if (stage == "mouse")
                {
                    yield return Click("Settings");
                    yield return Click("InputTab");
                    yield return Click("RightClick");
                    yield return Click("Numbers");
                    yield return Click("EnterKey");
                    yield return Click("DisplayTab");
                    yield return Click("Motion");
                    yield return Click("Contrast");
                    yield return Click("ColorPicker");
                    yield return Click("Deutan");
                    yield return Click("Accept");
                    yield return Click("Accept");
                }
                yield return Click("Depart");
                Check(Read("chapter").Contains("1 / 3"), "First speech");
                yield return Capture("Prologue");
                if (stage == "mouse")
                {
                    yield return Click("Advance");
                }
                else
                {
                    yield return Press(Key.Enter);
                }
                Check(Read("chapter").Contains("2 / 3"), "One Enter");
                yield return Capture("Signature");
            }
            else
            {
                yield return Click("Continue");
            }

            if (stage == "middle" || stage == "quick" || stage == "mouse")
            {
                Check(Read("chapter").Contains("2 / 3"), "Restored speech");
                yield return Click("Advance");
                yield return Capture("Warning");
                yield return Click("Advance");
                yield return Capture("Coins");
                yield return Click("Slot3");
                Check(!GameObject.Find("Lower").GetComponent<Button>().interactable, "Blocked anchor");
                if (stage == "mouse")
                {
                    yield return Click("Help");
                }
                else
                {
                    yield return Press(Key.F1);
                }
                yield return Capture("Help");
                yield return Press(Key.Digit1);
                yield return Click("CloseHelp");
                Check(!GameObject.Find("Lower").GetComponent<Button>().interactable, "Help guards board");
                yield return Press(Key.Digit1);
                if (stage == "mouse")
                {
                    Check(!GameObject.Find("Lower").GetComponent<Button>().interactable, "Numbers off");
                    yield return Click("Slot1");
                    yield return Press(Key.Enter);
                    Check(Read("total") == "0냥", "Submit off");
                    yield return Click("Lower");
                }
                else
                {
                    Check(Read("preview").Contains("24냥"), "Pair preview");
                    yield return Capture("Pair");
                    yield return Press(Key.Enter);
                    yield return Press(Key.Enter);
                    yield return new WaitForSecondsRealtime(0.82f);
                }
                Check(Read("total") == "24냥", "One pair only");
                yield return Click("Slot2");
                yield return Capture("Hairpin");
                yield return LowerOnce();
                Check(Read("total") == "81냥", "Third row");
                yield return Capture("Bells");
                yield return Click("Slot3");
                Check(Read("preview").Contains("108냥"), "Open bell");
                yield return Capture("OpenBell");
            }

            if (stage == "finish" || stage == "quick" || stage == "mouse")
            {
                Check(Read("total") == "81냥" && Read("preview").Contains("108냥"), "Restored third choice");
                yield return Click("ToTitle");
                yield return Capture("Continue");
                yield return Click("Depart");
                Check(Selection == "Back", "Overwrite safe focus");
                yield return Capture("Overwrite");
                yield return Click("Back");
                yield return Click("Continue");
                Check(Read("preview").Contains("108냥"), "No overwrite");
                yield return LowerOnce();
                Check(Read("payout") == "108냥", "Visible price");
                yield return Capture("OpenResult");
                yield return Click("Replay");
                yield return ToLastRow();
                yield return Click("Slot2");
                yield return Capture("Mist");
                yield return LowerOnce();
                Check(Read("payout") == "135냥", "Mist price");
                yield return Capture("MistResult");
                yield return Click("Replay");
                yield return ToLastRow();
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                if (stage == "mouse")
                {
                    Check(Read("total") == "81냥", "Right click off");
                    yield return Click("Recover");
                }
                Check(Read("payout") == "81냥", "Recover");
                yield return Capture("Recovered");
                yield return Click("NextNight");
                Check(Read("payout") == "0 / 290냥" && Read("breakdown").Contains("1 / 4"), "Reset night");
                yield return Capture("FirstNight");
                yield return Click("NextNight");
                yield return Click("Continue");
                Check(Read("payout") == "0 / 290냥", "Restore night");
                yield return Click("ToTitle");
                yield return Click("Depart");
                yield return Click("Accept");
                Check(Read("chapter").Contains("1 / 3"), "New voyage confirmed");
                yield return Click("SkipStory");
                Check(Read("total") == "0냥", "Do not skip practice");
            }

            Debug.Log($"[Title] voyage {stage} failures={failures}");
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
#endif
