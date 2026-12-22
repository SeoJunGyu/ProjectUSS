#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using AfterRiver.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private void CheckScore(string expected)
        {
            int playing = 0;
            foreach (var source in FindAnyObjectByType<HarborOpening>().GetComponents<AudioSource>())
            {
                if (source.outputAudioMixerGroup.name != "BGM" || !source.isPlaying) continue;
                playing++;
                Check(source.clip.name == expected && source.volume > .1f, expected + " playing alone");
            }
            Check(playing == 1, "One track for " + expected);
        }

        private IEnumerator CheckFirstEvening(bool tutorial)
        {
            yield return Click("Depart");
            yield return Capture("StartChoice");
            yield return Click(tutorial ? "ReplayTutorial" : "Accept");
            yield return new WaitForSecondsRealtime(3.35f);
            Check(Read("Speaker") == "강림차사", "Story on either route");
            for (int line = 0; line < (tutorial ? 5 : 4); line++)
            {
                Check(Read("BeginShiftText") == "다음", "Next while typing");
                yield return Click("BeginShift");
                Check(Read("BeginShiftText") == "다음", "Next after revealing");
                if (line == 4) Check(Read("Dialogue").Contains("달토끼"), "Guided order");
                if (line == 3) yield return Capture("Threat");
                yield return Click("BeginShift");
            }
            yield return new WaitForSecondsRealtime(1.22f);
            Check((GameObject.Find("FirstHaulFocus") != null) == tutorial, "Optional guide");
            yield return Capture(tutorial ? "GuidedRiver" : "FreeRiver");
            for (int i = 0; i < 5; i++)
            {
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return Press(Key.Space);
                if (i == 0)
                {
                    yield return Click("ShiftPause");
                    yield return Click("ShiftTitle");
                    yield return new WaitForSecondsRealtime(.86f);
                    yield return Click("Continue");
                    yield return new WaitForSecondsRealtime(1.4f);
                    Check(GameObject.Find("Order") == null, "No repeated officer");
                }
            }
            yield return new WaitForSecondsRealtime(.53f);
            yield return Click("ConfirmReport");
            yield return new WaitForSecondsRealtime(2.83f);
            Check(Read("Speaker") == "여우 상인", "Merchant after first payment");
            yield return Click("BeginShift");
            Check(Read("Dialogue").Contains("자네 신입인가?"), "Merchant calls player");
            yield return Capture("Merchant");
            for (int i = 0; i < 2; i++)
            {
                yield return Click("DialoguePanel");
                yield return Click("BeginShift");
            }
            yield return Capture("Invitation");
            yield return Click("BeginShift");
            yield return new WaitForSecondsRealtime(.55f);
            yield return Click("EnterMarket");
            yield return new WaitForSecondsRealtime(.95f);
            Check((GameObject.Find("MarketGuide") != null) == tutorial, "Optional shop guide");
            if (tutorial)
            {
                yield return Capture("ShopGuide");
                yield return Click("CloseMarketGuide");
            }
            yield return Click("Tomorrow");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return SkipDailyTales();
            Check(GameObject.Find("DayBriefing") != null, "Mandatory second day news");
            yield return Capture("DayNews");
            yield return Click("StartHauling");
        }

        private IEnumerator CheckMarket(string stage)
        {
            if (stage == "shopGuide" || stage == "shopFree")
            {
                yield return CheckFirstEvening(stage == "shopGuide");
                yield break;
            }
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(2.05f);
            if (stage == "shopSun")
            {
                yield return Click("Buy0");
                yield return new WaitForSecondsRealtime(.76f);
                Check(Read("BagName0").Contains("해시계") && Read("Wallet").Contains("40닢"), "Buy sundial");
                yield return Click("Tomorrow");
                yield return new WaitForSecondsRealtime(.7f);
                yield return SkipDailyTales();
                yield return Capture("ContrastDay");
                yield return Click("StartHauling");
                for (int turn = 1; turn <= 5; turn++)
                {
                    yield return Click("Charm0");
                    bool bonus = turn == 2 || turn == 4;
                    Check(Read("Guidance").Contains(bonus ? "품삯 +16%" : "보너스 없음"), "Next turn " + turn);
                    if (turn == 2) yield return Capture("Sundial");
                    yield return MoveBottle(164, true);
                    yield return MoveBottle(572, true);
                    Check(Read("Amount").Contains(bonus ? "1.16" : "1.00"), "Sundial pay " + turn);
                    yield return MoveBottle(572, false);
                    yield return Press(Key.Space);
                }
                yield break;
            }
            if (stage == "shopPending")
            {
                Check(GameObject.Find("DayBriefing") != null, "Unconfirmed briefing restored");
                yield return Click("StartHauling");
                yield return Click("ShiftBook");
                yield return Click("ReviewDay");
                Check(Read("StartHaulingText") == "도감으로", "Review from book");
                yield return Press(Key.Escape);
                yield return Click("Dismiss");
                yield return Capture("SecondDay");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return Press(Key.Space);
                Check(Read("ShiftPay").Contains("15 / 56"), "Bought bonuses");
                yield return Capture("Bought");
                yield break;
            }
            if (stage == "shopChain" || stage == "shopDay")
            {
                CheckScore("CrossingSong");
                Check(Read("ShiftPay").Contains(" / 56"), "Day 2 quota");
                if (stage == "shopDay")
                {
                    Check(GameObject.Find("DayBriefing") == null, "Briefing shown only once");
                    Check(Read("ShiftPay").Contains("15 / 56"), "Reopen second day pay");
                    yield return MoveBottle(708, true);
                    yield return MoveBottle(1116, false);
                    yield return Press(Key.Space);
                    Check(Read("ShiftPay").Contains("29 / 56"), "Reopened gear stays equipped");
                    yield return Click("Charm0");
                    Check(Read("Guidance").Contains("조건 미달"), "Missed charm reason");
                    yield return Click("Charm1");
                    Check(Read("Guidance").Contains("인양에서 발동"), "Active charm reason");
                    yield return Click("ShiftReport");
                    yield return new WaitForSecondsRealtime(.48f);
                    Check(Read("ReportStatus").Contains("27닢 부족"), "Cannot pay with market wallet");
                    yield return Click("CancelReport");
                    for (int i = 0; i < 3; i++)
                    {
                        yield return MoveBottle(164, true);
                        yield return MoveBottle(572, false);
                        yield return Press(Key.Space);
                    }
                    yield return new WaitForSecondsRealtime(.46f);
                    Check(Read("QuotaDue") == "-56닢", "Second day quota");
                    yield return Click("ConfirmReport");
                    yield return new WaitForSecondsRealtime(1.42f);
                    Check(Read("OpeningWallet") == "27닢", "Expenses carried to day two");
                    yield return Capture("SecondPaid");
                    yield break;
                }
                yield return Click("ShiftBook");
                yield return Click("BookItems");
                yield return Capture("IndexOnRiver");
                yield return Click("BookClose");
                yield return Click("Dismiss");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, true);
                Check(Read("Amount").Contains("1.49") && Read("Amount").Contains("19닢"), "49 percent preview");
                yield return Capture("FourPreview");
                yield return MoveBottle(572, false);
                yield return new WaitForSecondsRealtime(1.42f);
                yield return Capture("FourChain");
                yield return new WaitForSecondsRealtime(1.7f);
                Check(Read("ShiftPay").Contains("19 / 56"), "Four charm chain");
                yield return Click("ShiftTest");
                yield return Click("Test0");
                yield return Click("ShiftTest");
                yield return Click("Test-1");
                Check(Read("SoulCount").Contains("4 / 4") && Read("ShiftRank").Contains("2일차"), "Restore real bag");
                yield break;
            }
            if (stage == "shopEnter")
            {
                yield return Click("EnterMarket");
                yield return new WaitForSecondsRealtime(2f);
                CheckScore("MarketSong");
                Check(Read("Wallet").Contains("50닢"), "Schema 6 to market");
                Check(Read("WareName0").Contains("달빗") && Read("WareName1").Contains("연지갑") &&
                    Read("WareName2").Contains("솔잎"), "First three");
                yield return Capture("Market");
                yield return Click("MarketTitle");
                yield return new WaitForSecondsRealtime(2.35f);
                CheckScore("HarborSong");
                yield return Click("Continue");
                yield return new WaitForSecondsRealtime(2f);
                CheckScore("MarketSong");
                yield return Click("MarketBook");
                yield return Capture("CharmBook1");
                yield return Click("BookNext");
                yield return Capture("CharmBook2");
                Check(GameObject.Find("EntryTitle6") == null, "Only six unlocked entries on page two");
                bool foundSun = false;
                for (int i = 0; i < 6; i++)
                {
                    string name = Read("EntryTitle" + i);
                    if (!name.Contains("해시계")) continue;
                    foundSun = name.Contains("품삯 +16%") && Read("EntryRule" + i).Contains("2번째와 4번째");
                }
                Check(foundSun, "Sundial");
                yield return Click("BookPrev");
                yield return Press(Key.Escape);
                yield return Click("Buy0");
                yield return Capture("Purchase");
                yield return new WaitForSecondsRealtime(.58f);
                yield return Click("Buy0");
                Check(Read("Wallet").Contains("40닢"), "Double purchase ignored");
                yield return Click("Buy2");
                yield return new WaitForSecondsRealtime(.75f);
                Check(Read("Wallet").Contains("31닢"), "Buy two");
                yield return Click("Restock");
                yield return Capture("RestockCost");
                yield return Click("CancelRestock");
                Check(Read("Wallet").Contains("31닢"), "Cancel restock free");
                yield return Click("Restock");
                yield return Click("ConfirmRestock");
                yield return Click("Restock");
                Check(Read("Wallet").Contains("27닢"), "Only one refresh");
                yield return Capture("FreshStock");
                yield break;
            }
            if (stage == "shopResume")
            {
                CheckScore("MarketSong");
                Check(Read("BagName0").Contains("달빗") && Read("BagName1").Contains("솔잎"), "Saved order");
                Check(Read("RestockText").Contains("사용 완료") && Read("Wallet").Contains("27닢"), "Restock saved");
                yield return Capture("RestoredMarket");
                yield return Click("Tomorrow");
                yield return new WaitForSecondsRealtime(2f);
                yield return SkipDailyTales();
                CheckScore("CrossingSong");
                Check(Read("Spirit1").Contains("꽃각시") && Read("Spirit4").Contains("연화령"), "New spirits");
                yield return Capture("NewDay");
                yield break;
            }
            int last = stage[stage.Length - 1] - '1';
            yield return Click("Buy0");
            yield return Capture("Replace" + (last + 1));
            yield return Click("KeepGear");
            Check(Read("Wallet").Contains("50닢"), "Cancel trade");
            yield return Click("Buy0");
            yield return Click("Swap" + last);
            Check(Read("Wallet").Contains("50닢"), "Selection does not charge");
            yield return Click("ConfirmExchange");
            yield return new WaitForSecondsRealtime(.7f);
            Check(Read("BagName" + last).Contains("연지갑") && Read("Wallet").Contains("40닢"), "Trade charged once");
            yield return Capture("Swapped" + (last + 1));
        }
    }
}
#endif
