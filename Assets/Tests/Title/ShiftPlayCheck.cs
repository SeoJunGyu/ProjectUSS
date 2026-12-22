#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using AfterRiver.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private IEnumerator MoveBottle(float x, bool held, bool cancel = false, float y = 152)
        {
            var board = GameObject.Find("FirstShift").transform;
            var point = new MouseState { position = board.TransformPoint(new Vector3(x - 640, 360 - y)) };
            InputSystem.QueueStateEvent(mouse, point.WithButton(MouseButton.Left, held).WithButton(MouseButton.Right, cancel));
            yield return null;
            yield return null;
        }

        private IEnumerator CheckMusic()
        {
            yield return Click("Settings");
            yield return Click("AudioTab");
            var musicSlider = GameObject.Find("Music").GetComponent<TitleVolumeSlider>();
            var sfxSlider = GameObject.Find("Effects").GetComponent<TitleVolumeSlider>();
            float[] samples = new float[4096];
            AudioListener.GetOutputData(samples, 0);
            musicSlider.value = 0;
            yield return CheckPeak(samples, "Wind only", true);
            sfxSlider.value = 0;
            yield return CheckPeak(samples, "Silent", false);
            musicSlider.value = 20;
            yield return CheckPeak(samples, "Title song", true);
            CheckScore("HarborSong");
            yield return Click("Accept");
            yield return Click("Depart");
            yield return new WaitForSecondsRealtime(3.2f);
            CheckScore("Judgment");
            yield return CheckPeak(samples, "Judgment only", true);
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(.73f);
            int mixing = 0;
            foreach (var track in FindAnyObjectByType<HarborOpening>().GetComponents<AudioSource>())
            {
                if (track.outputAudioMixerGroup.name != "BGM" || !track.isPlaying) continue;
                if (track.volume > 0 && track.volume < (track.clip.name == "Judgment" ? .29f : .36f)) mixing++;
            }
            Check(mixing == 2, "Both tracks fading");
            yield return new WaitForSecondsRealtime(1.28f);
            CheckScore("CrossingSong");
            yield return CheckPeak(samples, "River song", true);
            var opening = FindAnyObjectByType<HarborOpening>();
            foreach (var source in opening.GetComponents<AudioSource>())
            {
                bool music = source.clip.name == "CrossingSong" || source.clip.name == "HarborSong" ||
                    source.clip.name == "Judgment" || source.clip.name == "MarketSong";
                Check(source.outputAudioMixerGroup.name == (music ? "BGM" : "SFX"), "Group " + source.clip.name);
                Check(source.mute != music, "Mute " + source.clip.name);
                if (music) Check(source.isPlaying == (source.clip.name == "CrossingSong"), "Only river score");
            }
            yield return MoveBottle(164, true);
            yield return MoveBottle(572, false);
            yield return Press(Key.Space);
            yield return MoveBottle(708, true);
            yield return MoveBottle(1116, false);
            yield return Press(Key.Space);
            yield return MoveBottle(164, true, false, 237);
            yield return MoveBottle(572, true, false, 237);
            Check(Read("Guidance").Contains("할당 달성"), "Goal before release");
            yield return MoveBottle(572, false, false, 237);
            yield return new WaitForSecondsRealtime(1.53f);
            yield return Capture("Receipt");
            Check(Read("Receipt").Contains("할당 달성"), "Quota feedback");
            Check(Read("ShiftPay").Contains("36 / 36"), "Exact daily target");
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(2);
            yield return CheckPeak(samples, "Return song", true);
            Debug.Log("[Shift] score failures=" + failures);
            Application.Quit(failures == 0 ? 0 : 1);
        }

        private IEnumerator CheckFreeStart()
        {
            yield return Click("Depart");
            Check(GameObject.Find("ReplayTutorial") != null, "Offer tutorial even after execution");
            yield return Click("Accept");
            yield return new WaitForSecondsRealtime(3.3f);
            Check(Read("Speaker") == "강림차사", "Free start keeps story");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.2f);
            Check(GameObject.Find("Order") == null && GameObject.Find("FirstHaulFocus") == null &&
                GameObject.Find("FirstStroke") == null && GameObject.Find("FirstLesson") == null, "Free start");
            yield return Capture("FreeRun");
            yield return MoveBottle(572, true);
            yield return MoveBottle(164, false);
            yield return Press(Key.Space);
            Check(Read("ShiftPay").Contains("12 / 36"), "Reverse route after restart");
        }

        private IEnumerator CheckTutorialReset()
        {
            yield return Click("Depart");
            yield return new WaitForSecondsRealtime(.3f);
            Check(Selection == "Back", "Safe focus on cancel");
            yield return Capture("RestartChoice");
            yield return Press(Key.LeftArrow);
            Check(Selection == "ReplayTutorial", "Keyboard tutorial choice");
            yield return Press(Key.Escape);
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(1.35f);
            Check(Read("ShiftPay").Contains("12 / 36") && GameObject.Find("FirstHaulFocus") == null,
                "Cancel preserves previous free play");
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(.75f);
            yield return Click("Depart");
            yield return Click("ReplayTutorial");
            yield return new WaitForSecondsRealtime(3.3f);
            Check(Read("Speaker") == "강림차사", "Replay officer");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.12f);
            Check(GameObject.Find("FirstHaulFocus") != null && Read("ShiftPay").Contains(" 0 / 36"),
                "Replay starts with fresh tutorial");
            Check(FindAnyObjectByType<TitleController>().Settings.music == 0, "Keep audio settings");
            yield return MoveBottle(572, true);
            yield return MoveBottle(164, false);
            Check(Read("ShiftPay").Contains(" 0 / 36"), "Reverse blocked after reset");
            yield return MoveBottle(164, true);
            yield return MoveBottle(572, false);
            yield return Press(Key.Space);
            Check(Read("ShiftPay").Contains("13 / 36") && GameObject.Find("FirstHaulFocus") == null,
                "Tutorial can be completed again");
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(.75f);
            yield return CheckFreeStart();
        }

        private IEnumerator CheckReport(string stage)
        {
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(1.4f);
            if (stage == "reportStamp")
            {
                Check(Read("TodayGross") == "60닢" && Read("NetPay") == "+24닢", "Reopen review");
                yield return Click("ConfirmReport");
                yield return new WaitForSecondsRealtime(.16f);
                yield return Capture("Impact");
                Check(GameObject.Find("SealDust") != null, "Pooled dust at impact");
                Check(GameObject.Find("PaidSeal") != null && GameObject.Find("ConfirmReport") == null, "Stamp");
                yield return Capture("Stamp");
                yield break;
            }
            if (stage == "reportRestore")
            {
                Check(GameObject.Find("SealDust") == null, "No repeated dust");
                Check(Read("ReportHeading") == "정산 완료" && Read("ClosingWallet") == "24닢", "Recover credit");
                Check(GameObject.Find("ConfirmReport") == null && Read("ReportStats").Contains("인양 5회"), "No double pay");
                yield return new WaitForSecondsRealtime(1f);
                Check(Read("Speaker") == "여우 상인", "Resume after stamp");
                yield return Click("SkipStory");
                yield return new WaitForSecondsRealtime(.55f);
                yield return Capture("Settled");
                yield return Click("ReportTitle");
                yield return new WaitForSecondsRealtime(.75f);
                yield return Click("Storage");
                yield return Click("Manage1");
                Check(Read("Message").Contains("보유 24닢"), "Settlement in save details");
                yield return Capture("StorageAfter");
                yield break;
            }
            if (stage == "report35")
            {
                yield return Capture("LateRiver");
                yield return Press(Key.Escape);
                yield return Capture("Paused");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                Check(Read("ShiftPay").Contains("35 / 36"), "Paused river");
                yield return Click("ResumeRiver");
                yield return Click("ShiftBook");
                yield return Click("Dismiss");
                yield return Click("ShiftHelp");
                yield return Capture("Help");
                yield return Press(Key.Escape);
            }
            yield return Click("ShiftReport");
            yield return new WaitForSecondsRealtime(.45f);
            if (stage == "report60")
            {
                Check(Read("TodayGross") == "60닢" && Read("QuotaDue") == "-36닢", "60 less 36");
                Check(Read("NetPay") == "+24닢" && Read("ClosingWallet") == "24닢", "Projected wallet");
                yield return Capture("Review");
                yield break;
            }
            if (stage == "report36")
            {
                Check(Read("ReportStatus").Contains("2회") && Read("NetPay") == "+0닢", "Two chances");
                yield return Capture("Exact");
                yield return Click("ConfirmReport");
                yield return new WaitForSecondsRealtime(1.35f);
                Check(Read("ClosingWallet") == "0닢" && Read("ReportHeading") == "정산 완료", "Exact payment");
                yield break;
            }
            Check(Read("ReportStatus").Contains("1닢 부족"), "Warning");
            if (stage == "reportFail")
            {
                yield return Click("ConfirmReport");
                Check(Read("SentenceHeading") == "참수", "Early execution");
                yield return new WaitForSecondsRealtime(2.9f);
                yield return Click("LeaveVerdict");
                yield return new WaitForSecondsRealtime(.8f);
                Check(!GameObject.Find("Continue").GetComponent<TitleButton>().interactable, "Cannot revive");
                yield break;
            }
            yield return Capture("Shortfall");
            yield return Click("CancelReport");
            Check(Read("ShiftPay").Contains("35 / 36"), "Cancel keeps pay");
            yield return MoveBottle(164, true);
            yield return MoveBottle(572, false);
            yield return Press(Key.Space);
            yield return new WaitForSecondsRealtime(.38f);
            Check(Read("ReportStats").Contains("인양 5회") && Read("ReportStatus").Contains("마지막"), "Final haul");
            yield return Capture("FinalHaul");
            yield return Click("ConfirmReport");
            yield return new WaitForSecondsRealtime(1.35f);
            Check(Read("ClosingWallet") == "12닢" && Read("ReportHeading") == "정산 완료", "Full stamp");
            yield return Capture("Paid");
        }

        private IEnumerator CheckShift(string stage)
        {
            if (Selection == "Skip") yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(.55f);
            bool resume = stage == "resume";
            bool quiet = stage == "quiet";
            if (stage.StartsWith("week"))
            {
                yield return CheckWeek(stage);
                Debug.Log("[Shift] " + stage + " failures=" + failures);
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if (stage.StartsWith("shop"))
            {
                yield return CheckMarket(stage);
                Debug.Log("[Shift] " + stage + " failures=" + failures);
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if (stage.StartsWith("report"))
            {
                yield return CheckReport(stage);
                Debug.Log("[Shift] " + stage + " failures=" + failures);
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if (stage == "reset")
            {
                yield return CheckTutorialReset();
                Debug.Log("[Shift] reset failures=" + failures);
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if (stage == "fail")
            {
                yield return Click("Depart");
                yield return new WaitForSecondsRealtime(3.3f);
                yield return Click("SkipStory");
                yield return new WaitForSecondsRealtime(1.1f);
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return Press(Key.Space);
                for (int i = 0; i < 4; i++)
                {
                    yield return MoveBottle(164, true);
                    yield return MoveBottle(164, false);
                    yield return Press(Key.Space);
                }
                Check(Read("SentenceHeading") == "참수", "Execution");
                yield return new WaitForSecondsRealtime(5.75f);
                yield return Capture("Failure");
                yield return new WaitForSecondsRealtime(2.9f);
                yield return Click("LeaveVerdict");
                yield return new WaitForSecondsRealtime(.7f);
                Check(!GameObject.Find("Continue").GetComponent<TitleButton>().interactable, "No continue after execution");
                yield return CheckFreeStart();
                Debug.Log("[Shift] fail failures=" + failures);
                Application.Quit(failures == 0 ? 0 : 1);
                yield break;
            }
            if (stage == "score")
            {
                yield return CheckMusic();
                yield break;
            }
            if (!resume)
            {
                yield return Click("Settings");
                if (quiet)
                {
                    yield return Click("DisplayTab");
                    yield return Click("Transitions");
                    yield return Click("Motion");
                    yield return Click("Contrast");
                    yield return Click("ColorPicker");
                    yield return Click("Deutan");
                    yield return Click("Accept");
                }
                yield return Click("AudioTab");
                GameObject.Find("Music").GetComponent<TitleVolumeSlider>().value = 0;
                if (quiet) GameObject.Find("Effects").GetComponent<TitleVolumeSlider>().value = 0;
                yield return Click("Accept");
                var settings = FindAnyObjectByType<TitleController>().Settings;
                Check(settings.music == 0 && (settings.effects == 0) == quiet, "Isolate SFX");
                if (quiet) Check(settings.reduceMotion && settings.highContrast && !settings.transitions, "Accessibility");
            }
            yield return Click(resume ? "Continue" : "Depart");
            if (!resume && !quiet)
            {
                yield return new WaitForSecondsRealtime(1.31f);
                yield return Capture("Crossing");
            }
            yield return new WaitForSecondsRealtime(resume ? 1.2f : quiet ? .3f : 3.15f);
            if (resume)
            {
                Check(Read("ShiftPay").Contains("13 / 36"), "Saved pay");
                Check(Read("SoulCount").Contains("4명"), "Saved souls");
                for (int i = 0; i < 4; i++)
                {
                    yield return MoveBottle(164, true);
                    yield return MoveBottle(572, false);
                    yield return Press(Key.Space);
                }
                string pay = Read("ShiftPay");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return new WaitForSecondsRealtime(.3f);
                yield return Capture("EndOfShift");
                Check(GameObject.Find("DayReport") != null, "Automatic report");
                yield return Click("CancelReport");
                Check(pay == Read("ShiftPay") && Read("SoulCount").Contains("20명"), "Five hauls");
            }
            else
            {
                Check(Read("Speaker") == "강림차사", "Officer");
                Check(GameObject.Find("Quota") == null && GameObject.Find("Page") == null, "Story only");
                if (quiet) yield return Click("SkipStory");
                else
                {
                    if (!Read("Dialogue").EndsWith("보이느냐.")) yield return Click("DialoguePanel");
                    Check(Read("Dialogue").EndsWith("보이느냐."), "Complete sentence");
                    yield return Capture("Order");
                    yield return Click("DialoguePanel");
                    Check(Read("Speaker") == "강림차사", "Only the officer speaks");
                    Check(Read("BeginShiftText") == "다음", "Typewriter active");
                    yield return new WaitForSecondsRealtime(.26f);
                    Check(Read("Dialogue").Length > 0 && Read("Dialogue").Length < 40, "Partial line");
                    yield return Click("DialoguePanel");
                    Check(Read("Dialogue").EndsWith("찍힌다."), "Reveal without changing line");
                    yield return Press(Key.Enter);
                    yield return new WaitForSecondsRealtime(.42f);
                    yield return Capture("Gourd");
                    if (!Read("Dialogue").EndsWith("다섯 번이다.")) yield return Press(Key.Space);
                    yield return Click("BeginShift");
                    yield return Click("DialoguePanel");
                    Check(Read("Dialogue").Contains("목을 벤다"), "Death penalty");
                    yield return Capture("Orders");
                    yield return Click("BeginShift");
                    yield return Click("DialoguePanel");
                    Check(Read("BeginShiftText") == "다음" && Read("Dialogue").Contains("갓선비"), "Last instruction");
                    yield return Click("BeginShift");
                    yield return new WaitForSecondsRealtime(1.08f);
                }
                Check(GameObject.Find("Order") == null, "Reached river");
                Check(Read("ShiftPay").Contains(" 0 / 36"), "Dialogue does not spend a turn");
                Check(GameObject.Find("FirstHaulFocus") != null, "First route highlighted");
                yield return Capture("River");
                yield return Click("ShiftTest");
                yield return Click("Test0");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return Press(Key.Space);
                yield return Click("ShiftTest");
                yield return Click("Test-1");
                Check(GameObject.Find("FirstHaulFocus") != null && Read("SoulCount").Contains("인계 0명"),
                    "Comparison cannot complete tutorial");
                yield return Press(Key.F1);
                yield return Capture("Help");
                yield return Press(Key.Escape);
                yield return Click("ShiftBook");
                yield return Capture("Book");
                yield return Click("Dismiss");
                yield return MoveBottle(70, true);
                yield return MoveBottle(70, false);
                yield return MoveBottle(164, true);
                yield return MoveBottle(300, true, true);
                yield return MoveBottle(300, false);
                yield return MoveBottle(164, true);
                yield return Press(Key.Escape);
                yield return MoveBottle(164, false);
                yield return MoveBottle(164, true);
                FindAnyObjectByType<ShiftController>().SendMessage("OnApplicationFocus",false);
                yield return MoveBottle(164, false);
                yield return MoveBottle(708, true);
                yield return MoveBottle(1116, false);
                yield return MoveBottle(572, true);
                yield return MoveBottle(164, false);
                yield return MoveBottle(164, true);
                yield return MoveBottle(164, false, false, 237);
                yield return MoveBottle(164, true);
                yield return MoveBottle(300, true);
                Check(Read("Guidance").Contains("2 / 4"), "Next target");
                yield return Capture("NextSoul");
                yield return MoveBottle(300, false);
                Check(Read("ShiftPay").Contains(" 0 / 36") && Read("SoulCount").Contains("인계 0명"), "Bad routes cost nothing");
                Check(GameObject.Find("FirstHaulFocus") != null, "Guide survives retries");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, true);
                yield return MoveBottle(164, true);
                yield return Capture("Hand");
                Check(Read("SoulCount").Contains("+3"), "Bonus badges");
                Check(Read("SoulCount").Contains("4 / 4"), "Reverse drag");
                yield return MoveBottle(164, false);
                yield return new WaitForSecondsRealtime(.28f);
                yield return Capture("Suction");
                yield return new WaitForSecondsRealtime(1.12f);
                Check(Read("ShiftPay").Contains("13 / 36"), "First pay");
                Check(GameObject.Find("FirstHaulFocus") == null, "Guide removed after payment");
                yield return Click("ShiftTest");
                yield return Capture("Comparison");
                int[] totals = {19,21,28,30,32};
                int index = 0;
                foreach (int n in new[]{0,1,4,5,6})
                {
                    if (n != 0) yield return Click("ShiftTest");
                    yield return Click("Test"+n);
                    yield return MoveBottle(164, true);
                    yield return MoveBottle(572, false);
                    if (n == 6)
                    {
                        if (!quiet) yield return new WaitForSecondsRealtime(1.01f);
                        yield return CheckPeak(new float[2048], "Six notes with BGM muted", !quiet);
                        yield return Capture("Cascade");
                    }
                    yield return new WaitForSecondsRealtime(2.31f);
                    Debug.Log("[Shift] "+n+" "+Read("Amount")+" "+Read("SoulCount"));
                    Check(Read("ShiftPay").Contains(" "+totals[index++]+" /"),"Payout "+n);
                    if (n == 6) yield return Capture("Six");
                }
                yield return Click("ShiftTest");
                yield return Click("Test-1");
                Check(Read("ShiftPay").Contains("13 / 36"),"Isolated comparison");
                Check(Read("Amount").Contains("13닢"), "Restored formula");
                yield return Capture("Restored");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, true);
                yield return Press(Key.Escape);
                yield return MoveBottle(572, false);
                Check(Read("ShiftPay").Contains("13 / 36"), "Cancel after returning");
            }
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(.65f);
            yield return Capture("Return");
            Check(GameObject.Find("Continue") != null,"Can continue");
            if (resume) yield return CheckFreeStart();
            Debug.Log("[Shift] "+stage+" failures="+failures);
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
#endif
