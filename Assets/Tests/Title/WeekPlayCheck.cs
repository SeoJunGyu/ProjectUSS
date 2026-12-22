#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using System.IO;
using AfterRiver.Harvest;
using AfterRiver.Saves;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private string ShiftFile()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-testProfile");
            string key = System.Guid.Parse(args[index + 1]).ToString("N");
            return Path.Combine(output, "Profiles", key, "slot.json");
        }

        private ShiftProgress ReadShift()
        {
            return JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(ShiftFile())).shifts[0];
        }

        private IEnumerator SkipDailyTales()
        {
            Check(GameObject.Find("Order") != null && Read("Chapter").Contains("나루에 든 넋"), "Morning tale");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.08f);
            Check(GameObject.Find("DayBriefing") != null, "Daily briefing after tale");
        }

        private IEnumerator WatchFirstCommand()
        {
            yield return Click("ConfirmReport");
            var saved = JsonUtility.ToJson(ReadShift());
            Check(ReadShift().IsCleared && ReadShift().TotalPaid == 720, "Settlement saved before scene");
            float timeout = Time.realtimeSinceStartup + 6;
            while (GameObject.Find("FirstCommand") == null && Time.realtimeSinceStartup < timeout)
                yield return null;
            Check(GameObject.Find("FirstCommand") != null, "Ending starts");
            float start = Time.realtimeSinceStartup;
            IEnumerator AtScene(float time, string frame)
            {
                while (Time.realtimeSinceStartup - start < time) yield return null;
                yield return Capture(frame);
            }
            yield return AtScene(3.66f, "SevenSeals");
            yield return AtScene(7.64f, "LastEdict");
            yield return AtScene(14.03f, "NameInBottle");
            Check(Read("FinalWords").Contains("내 이름"), "Appointment releases name");
            yield return AtScene(17.13f, "MotherCalls");
            Check(Read("FinalWords").Contains("무진아"), "Mother recognizes Mujin");
            yield return AtScene(20.42f, "AnswersMother");
            Check(Read("SpeakerBefore") == "무진" && Read("FinalWords").Contains("어머니"), "Freed ferryman");
            yield return AtScene(22.51f, "Departing");
            yield return AtScene(27.0f, "ChangingSeats");
            yield return AtScene(31.06f, "NextArrival");
            yield return AtScene(34.14f, "ChiefSpeaks");
            Check(Read("SpeakerBefore") == "수석 차사" && Read("FinalWords") == "고개를 들어라.", "Chief speaks first");
            yield return AtScene(36.36f, "ChangingName");
            Check(GameObject.Find("RedScarf") != null && GameObject.Find("Robes") != null, "Two portraits overlap");
            yield return AtScene(38.85f, "NewGangrim");
            Check(Read("SpeakerAfter") == "강림차사" && GameObject.Find("RedScarf") == null, "Identity transferred");
            Check(Read("FinalWords") == "고개를 들어라. 네 이름이 이 명부에 보이느냐.", "Opening command");
            yield return AtScene(40.0f, "PassGourd");
            yield return AtScene(43.65f, "FirstDayAgain");
            yield return AtScene(46.75f, "NewRecord");
            Check(Read("Shortfall").Contains("720닢") && Read("SentenceHeading") == "수석 차사 임명", "Final ledger");
            yield return Click("ReplayEnding");
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Click("EndingDialogue");
            Check(Read("FinalWords") == "일곱 날을 다 채웠구나.", "Reveal ending dialogue");
            yield return Click("SkipEnding");
            yield return new WaitForSecondsRealtime(1);
            Check(saved == JsonUtility.ToJson(ReadShift()), "Replay does not settle twice");
            yield return Click("RestartShift");
            yield return new WaitForSecondsRealtime(3.2f);
            Check(Read("Speaker") == "강림차사" && ReadShift().day == 1 && ReadShift().wallet == 0, "New first day");
        }

        private IEnumerator CheckEndingFromTitle()
        {
            string before = File.ReadAllText(ShiftFile());
            var button = GameObject.Find("Continue").GetComponent<AfterRiver.Presentation.TitleButton>();
            Check(button.interactable && button.GetComponentInChildren<UnityEngine.UI.Text>().text == "엔딩 다시 보기",
                "Offer replay for a completed save");
            yield return Hover("Continue");
            yield return Capture("ReplayTitle");
            for (int attempt = 0; attempt < 2; attempt++)
            {
                yield return Click("Continue");
                yield return new WaitForSecondsRealtime(1.9f);
                Check(GameObject.Find("FirstCommand") != null && GameObject.Find("DayReport") == null,
                    "Replay without billing");
                if (attempt == 0) yield return Capture("ReplayFromTitle");
                yield return Click("SkipEnding");
                yield return new WaitForSecondsRealtime(1.1f);
                Check(Read("Shortfall").Contains("720닢") && Read("Shortfall").Contains(ReadShift().wallet + "닢"),
                    "Completed pay and wallet");
                yield return Click("LeaveVerdict");
                yield return new WaitForSecondsRealtime(.9f);
                Check(button.isActiveAndEnabled && button.interactable, "Return to title");
                Check(before == File.ReadAllText(ShiftFile()), "Replay keeps original file intact");
            }
        }

        private IEnumerator CheckRetry()
        {
            yield return Click("Depart");
            yield return new WaitForSecondsRealtime(3.3f);
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.14f);
            var start = ReadShift();
            yield return Click("ShiftReport");
            yield return new WaitForSecondsRealtime(.55f);
            yield return Click("ConfirmReport");
            yield return Press(Key.Space);
            Check(Read("Shortfall").Contains("인양 없이 업무 보고") && ReadShift().Shortfall == 36, "No haul");
            yield return Capture("NoHaul");
            yield return Click("RestartShift");
            yield return new WaitForSecondsRealtime(3.1f);
            var retry = ReadShift();
            Check(retry.tutorialRun && retry.orderPending && retry.randomState != start.randomState, "New first lesson");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.15f);
            Check(GameObject.Find("FirstHaulFocus") != null, "Unfinished tutorial preserved");
            yield return MoveBottle(164, true);
            yield return MoveBottle(572, false);
            float timeout = Time.realtimeSinceStartup + 5;
            while (GameObject.Find("Receipt") == null && Time.realtimeSinceStartup < timeout) yield return null;
            Check(Read("Receipt").Contains("+" + ReadShift().earnings + "닢"), "Receipt matches saved pay");
            yield return Capture("RetryReceipt");
            for (int i = 0; i < 4; i++)
            {
                yield return MoveBottle(164, true);
                yield return MoveBottle(164, false);
                yield return Press(Key.Space);
            }
            yield return Press(Key.Space);
            Check(Read("Shortfall").Contains("인양 기회 소진") && ReadShift().IsExecuted, "Second failure");
            yield return Capture("NoAttempts");
            yield return Click("RestartShift");
            yield return new WaitForSecondsRealtime(3.15f);
            Check(!ReadShift().tutorialRun && ReadShift().orderPending && ReadShift().actionId == 0, "Second restart");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.1f);
            Check(GameObject.Find("FirstHaulFocus") == null && GameObject.Find("Sentence") == null &&
                GameObject.Find("Receipt") == null && Read("ShiftPay").Contains("0 / 36"), "Clean free play");
            yield return Capture("NextRun");
        }

        private IEnumerator CheckClearedRestart()
        {
            var original = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(ShiftFile()));
            yield return Click("SkipEnding");
            yield return new WaitForSecondsRealtime(1.05f);
            yield return Capture("RunSummary");
            yield return Click("RestartShift");
            yield return new WaitForSecondsRealtime(3.2f);
            var reset = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(ShiftFile()));
            var run = reset.shifts[0];
            Check(reset.sequence == original.sequence + 1 && reset.settings.Equals(original.settings) &&
                run.equipped.Length == 0 && run.stock.Length == 0 && run.wallet == 0 &&
                run.day == 1 && run.Slots == 4 && run.Capacity == 4 && run.TotalPaid == 0 &&
                run.TotalDelivered == 0 && run.earnings == 0 && !run.repeatBottleChoice && !run.lastBottleOpen &&
                run.orderPending && !run.dailyStoryRead && !run.briefingPending && !run.promotionPending &&
                !run.IsChoosing && !run.restocked && System.Array.TrueForAll(run.gearLevels, level => level == 0),
                "One clean restart preserving settings");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.12f);
            yield return Click("ShiftReport");
            yield return new WaitForSecondsRealtime(.52f);
            yield return Click("ConfirmReport");
            yield return Press(Key.Space);
            Check(ReadShift().IsExecuted && ReadShift().Shortfall == 36, "Failure after promotion");
            yield return Click("LeaveVerdict");
            yield return new WaitForSecondsRealtime(.95f);
            yield return Click("Storage");
            yield return Capture("LastRunRecords");
        }

        private IEnumerator CompareGear(bool same)
        {
            yield return Click("Forge");
            yield return Click(same ? "Upgrade1" : "Upgrade2");
            yield return new WaitForSecondsRealtime(.48f);
            yield return Click("ForgeBack");
            yield return Click("Tomorrow");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return SkipDailyTales();
            yield return Click("StartHauling");
            var start = ReadShift();
            Check(start.wallet == 18 && start.gearLevels[same ? 1 : 2] == 1, "Identical cost");
            yield return MoveBottle(164, true);
            yield return MoveBottle(572, true);
            yield return Capture(same ? "Triple" : "ThreeSigns");
            yield return MoveBottle(572, false);
            yield return Press(Key.Space);
            var after = ReadShift();
            Check(after.delivered == (same ? 6 : 4), "First row compares gear");
            Debug.Log("[Week] same=" + same + " row=" + string.Join(",", new System.ArraySegment<int>(start.souls,0,8)) +
                " pay=" + after.earnings + " souls=" + after.delivered);
        }

        private IEnumerator ReadEncounter(string place)
        {
            Check(Read("Speaker") == place, "Place before spirit " + place);
            yield return Click("DialoguePanel");
            Check(Read("Dialogue").Contains("\n"), "Encounter revealed");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Capture("Encounter" + ReadShift().day);
            yield return Click("BeginShift");
        }

        private IEnumerator CheckFirstTales()
        {
            yield return ReadEncounter("뱃전");
            foreach (string name in new[] { "달토끼", "갓선비" })
            {
                Check(Read("Speaker") == name && Read("Chapter").StartsWith("1일차"), "First appearance " + name);
                yield return Click("DialoguePanel");
                Check(Read("Dialogue").Split('\n').Length == 3, "Reveal first tale");
                yield return new WaitForSecondsRealtime(.6f);
                yield return Capture(name == "달토끼" ? "MoonRabbit" : "Scholar");
                yield return Click("BeginShift");
            }
            yield return new WaitForSecondsRealtime(1.15f);
            var run = ReadShift();
            Check(!run.orderPending && run.dailyStoryRead && run.actionId == 0, "Stories saved without hauling");
            Check(GameObject.Find("Order") == null && GameObject.Find("DayBriefing") == null &&
                GameObject.Find("RiverRepeat") == null, "First board without cork");
        }

        private IEnumerator CheckWeek(string stage)
        {
            if (stage.StartsWith("weekView"))
            {
                yield return CheckPresentation(stage.Substring(8));
                yield break;
            }
            if (stage.StartsWith("weekPerf"))
            {
                yield return CheckPerformance(stage);
                yield break;
            }
            if (stage.StartsWith("weekSave"))
            {
                yield return CheckStorage(stage);
                yield break;
            }
            if (stage == "weekLantern")
            {
                yield return CheckLanternUI();
                yield break;
            }
            if (stage == "weekFirstSouls")
            {
                yield return Click("Depart");
                yield return new WaitForSecondsRealtime(3.3f);
                for (int i = 0; i < 12 && Read("Speaker") == "강림차사"; i++)
                    yield return Click("BeginShift");
                Check(!ReadShift().orderPending && !ReadShift().dailyStoryRead, "Order saved before first tale");
                yield return Press(Key.Escape);
                yield return new WaitForSecondsRealtime(.95f);
                yield return Click("Continue");
                yield return new WaitForSecondsRealtime(1.65f);
                yield return CheckFirstTales();
                yield break;
            }
            if (stage == "weekRetry")
            {
                yield return CheckRetry();
                yield break;
            }
            if (stage == "weekTitleReplay")
            {
                yield return CheckEndingFromTitle();
                yield break;
            }
            if (stage == "weekRun")
            {
                yield return WorkFortnight();
                yield break;
            }
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(1.8f);
            if (stage == "weekGoods")
            {
                yield return Capture("LateItems");
                Check(ReadShift().stock[5] == 42, "Late stock");
                yield return Click("Buy2");
                yield return new WaitForSecondsRealtime(.7f);
                Check(ReadShift().equipped[4] == 39 && ReadShift().wallet == 228, "Risk item price");
                yield break;
            }
            if (stage == "weekRisk")
            {
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Click("BeginShift");
                yield return Capture("OarClue");
                yield return Click("BeginShift");
                yield return Click("DialoguePanel");
                yield return new WaitForSecondsRealtime(.6f);
                Check(Read("Speaker") == "연화령" && Read("Dialogue").Contains("무진"), "Recovered name");
                yield return Capture("LightStory");
                yield return SkipDailyTales();
                yield return Click("StartHauling");
                yield return MoveBottle(164, true);
                yield return MoveBottle(844, true);
                yield return Capture("RiskPreview");
                yield return MoveBottle(844, false);
                yield return Capture("RiskChoice");
                var bottle = ReadShift();
                var planner = new HaulRules(JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text));
                var keep = planner.Choose(bottle, false);
                Check(keep.itemLoss == 35 && keep.trialLoss == 0, "Risk penalties");
                yield return Click("KeepBottle");
                yield return Press(Key.Space);
                Check(ReadShift().earnings == keep.Pay, "Risk payment");
                yield break;
            }
            if (stage == "weekFinish")
            {
                yield return Click("ConfirmReport");
                yield return new WaitForSecondsRealtime(3.26f);
                Check(ReadShift().IsCleared && GameObject.Find("FirstCommand") != null, "Exit during appointment");
                yield break;
            }
            if (stage == "weekRestart")
            {
                yield return CheckClearedRestart();
                yield break;
            }
            if (stage == "weekTriple" || stage == "weekThree")
            {
                yield return CompareGear(stage == "weekTriple");
                yield break;
            }
            if (stage == "weekFilmEnding")
            {
                yield return FilmEnding();
                yield break;
            }
            if (stage == "weekEnding")
            {
                yield return WatchFirstCommand();
                yield break;
            }
            if (stage == "weekSwap")
            {
                yield return Click("Buy0");
                yield return Click("ConfirmExchange");
                yield return Click("Swap0");
                yield return Click("Swap3");
                Check(ReadShift().wallet == 40 && ReadShift().equipped[3] == 7, "No payment on selection");
                yield return Capture("SwapPreview");
                yield return Click("KeepGear");
                yield return Click("Buy0");
                yield return Click("ConfirmExchange");
                Check(ReadShift().wallet == 40 && ReadShift().equipped[0] == 1, "Cleared on cancel");
                yield return Click("Swap1");
                yield return Click("ConfirmExchange");
                yield return new WaitForSecondsRealtime(.72f);
                Check(ReadShift().wallet == 30 && ReadShift().equipped[1] == 2, "One exchange");
                yield return Click("Tomorrow");
                yield return new WaitForSecondsRealtime(1.95f);
                yield return ReadEncounter("나루터");
                string[] names = { "꽃각시", "연화령" };
                foreach (string soul in names)
                {
                    Check(Read("Speaker") == soul, "Tale " + soul);
                    yield return Click("BeginShift");
                    Check(Read("Dialogue").Split('\n').Length == 3, "Reveal whole tale");
                    if (soul == "꽃각시")
                    {
                        yield return new WaitForSecondsRealtime(.5f);
                        yield return Capture("MorningTale");
                    }
                    yield return Click("BeginShift");
                }
                yield return new WaitForSecondsRealtime(1.15f);
                Check(ReadShift().dailyStoryRead && ReadShift().briefingPending, "Tales then briefing");
                yield return Click("StartHauling");
                Check(!ReadShift().briefingPending && ReadShift().equipped[1] == 2, "Morning start");
                yield break;
            }
            if (stage == "weekAuto" || stage == "weekKeep")
            {
                bool open = stage == "weekAuto";
                var before = ReadShift();
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, true);
                yield return MoveBottle(572, true, true);
                yield return MoveBottle(572, false);
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false, true);
                yield return MoveBottle(572, false);
                yield return MoveBottle(164, true, true);
                yield return MoveBottle(572, false);
                Check(JsonUtility.ToJson(before) == JsonUtility.ToJson(ReadShift()) &&
                    GameObject.Find("CorkChoice") == null, "Cancel before sealing");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return Click("BottleRepeat");
                Check(ReadShift().repeatBottleChoice && ReadShift().IsChoosing, "Wait for choice");
                yield return Capture("RepeatPrompt");
                yield return Click(open ? "OpenBottle" : "KeepBottle");
                yield return Press(Key.Space);
                Check(ReadShift().lastBottleOpen == open, "Remember response");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, true);
                Check(Read("Guidance").Contains(open ? "자동 마개 열기" : "자동 그대로 인계"), "Repeat hint");
                yield return Capture(open ? "AutoOpen" : "AutoKeep");
                yield return MoveBottle(572, false);
                yield return Press(Key.Space);
                var paid = ReadShift();
                Check(paid.actionId == before.actionId + 2 && paid.lastBottleOpen == open &&
                    !paid.IsChoosing && GameObject.Find("CorkChoice") == null, "No repeat prompt");
                Check(Read("RiverRepeatLabel") == (open ? "마개 열기 반복" : "그대로 인계 반복"), "Last choice on river");
                yield return Capture(open ? "RiverOpen" : "RiverKeep");
                yield return Click("GearInfo");
                Check(GameObject.Find("GearRepeat") == null, "No checkbox in smithy");
                yield return Click("ForgeBack");
                yield return Click("RiverRepeat");
                Check(!ReadShift().repeatBottleChoice && Read("RiverRepeatLabel") == "마개 선택 반복", "Disable on river");
                yield return Click("RiverRepeat");
                Check(ReadShift().repeatBottleChoice && ReadShift().lastBottleOpen == open, "Repeat last decision");
                yield return Click("RiverRepeat");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                Check(ReadShift().IsChoosing && !ReadShift().repeatBottleChoice, "Ask again");
                yield break;
            }
            if (stage == "weekFlow" || stage == "weekLoop")
            {
                var game = FindAnyObjectByType<AfterRiver.Presentation.ShiftController>();
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                if (stage == "weekLoop")
                {
                    var start = ReadShift();
                    yield return Press(Key.Space);
                    var later = ReadShift();
                    Check(later.actionId == 1 && later.delivered > start.delivered, "Skip keeps chain running");
                    float timeout = Time.realtimeSinceStartup + 4;
                    while (!game.ChargingChain && Time.realtimeSinceStartup < timeout) yield return null;
                    Check(game.ChargingChain && game.VisibleWave == 10, "Charge at tenth wave");
                    yield return Capture("LongChain");
                    yield return Press(Key.Escape);
                    Check(game.ChainArtAtRest, "Clean up interrupted charge");
                    Check(ReadShift().earnings == later.earnings && Read("ChainTitle") == "", "Bank chain");
                    yield return MoveBottle(164, true);
                    yield return MoveBottle(572, false);
                    Check(ReadShift().actionId == 2, "Continue playing after banking");
                    yield break;
                }
                foreach (int wave in new[] { 3, 4, 5, 9, 10, 15, 17 })
                {
                    if (wave % 5 == 0)
                    {
                        float timeout = Time.realtimeSinceStartup + 9;
                        while (!game.ChargingChain && Time.realtimeSinceStartup < timeout) yield return null;
                        Check(game.ChargingChain && game.VisibleWave == wave, "Windup " + wave);
                    }
                    Check(game.HasChainCall(wave), "Chain sound " + wave);
                    float deadline = Time.realtimeSinceStartup + 14;
                    while (!Read("ChainTitle").StartsWith(wave + "연쇄") && Time.realtimeSinceStartup < deadline)
                        yield return null;
                    Check(Read("ChainTitle").StartsWith(wave + "연쇄"), "Wave " + wave);
                    yield return Capture("Wave" + wave);
                }
                yield return new WaitForSecondsRealtime(2);
                var paid = ReadShift();
                Check(paid.delivered == 96 && paid.earnings == 242 && paid.actionId == 1, "Natural end");
                Check(Read("ChainTitle") == "", "No ongoing wave");
                Check(game.ChainArtAtRest, "Natural finish resets burst");
                yield return Capture("WaveEnd");
                yield break;
            }
            if (stage == "weekCalm")
            {
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return new WaitForSecondsRealtime(7.1f);
                Check(Read("ChainTitle") != "", "Automatic continuation with reduced motion");
                var game = FindAnyObjectByType<AfterRiver.Presentation.ShiftController>();
                Check(game.ChainArtAtRest && game.HasChainCall(game.VisibleWave), "Sound without moving effects");
                yield return Press(Key.Escape);
                var paid = ReadShift();
                Check(paid.delivered == 130 && paid.earnings == 407 && paid.actionId == 1, "Reduced motion payout");
                Check(Read("ChainTitle") == "", "No ongoing wave");
                yield return Capture("CalmResult");
                yield break;
            }
            if (stage == "weekMany")
            {
                yield return MoveBottle(164, true);
                yield return MoveBottle(844, false);
                var planner = new HaulRules(JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text));
                var bottle = ReadShift();
                var forecast = planner.Choose(bottle, true);
                Check(Read("Payout1").Contains(forecast.collected + "명") && Read("Payout1").Contains(forecast.Pay + "닢"), "Forecast includes chain");
                yield return Capture("CorkChain");
                yield return Click("OpenBottle");
                yield return new WaitForSecondsRealtime(1.44f);
                yield return Press(Key.Space);
                var current = ReadShift();
                var expected = planner.Resolve(bottle, forecast);
                if (forecast.Continues) expected = planner.ContinueChain(expected, forecast, out _);
                Check(current.delivered == expected.delivered && current.earnings == expected.earnings && current.actionId == 1, "Double then chain");
                yield return Capture("ChainSkip");
                yield break;
            }
            if (stage == "weekEcho")
            {
                yield return Click("ShiftBook");
                yield return Click("TaleEntry6");
                Check(Read("TaleName").Contains("산신령"), "Spirit tale");
                yield return Capture("MountainTale");
                yield return Click("TaleClose");
                yield return Click("Dismiss");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, true);
                yield return Capture("EchoDraw");
                yield return MoveBottle(572, false);
                var saved = ReadShift();
                Check(saved.actionId == 1 && saved.delivered > 8, "Chain saved at release");
                yield return new WaitForSecondsRealtime(1.18f);
                yield return Capture("FirstRefill");
                yield return new WaitForSecondsRealtime(.54f);
                Check(Read("ChainTitle").Contains("1연쇄"), "First wave");
                yield return Capture("Echo1");
                yield return new WaitForSecondsRealtime(1.12f);
                yield return Capture("Echo2");
                yield return new WaitForSecondsRealtime(1.14f);
                yield return Capture("Echo3");
                yield return new WaitForSecondsRealtime(2.19f);
                yield return Press(Key.Escape);
                yield return Capture("EchoResult");
                Check(ReadShift().earnings == saved.earnings && ReadShift().actionId == 1, "One payment");
                yield return MoveBottle(164, true);
                yield return MoveBottle(572, false);
                yield return Press(Key.Escape);
                Check(ReadShift().actionId == 2 && GameObject.Find("ShiftReport") != null, "Skip and restore");
                yield break;
            }
            if (stage == "weekPromotion")
            {
                yield return Click("EnterMarket");
                yield return new WaitForSecondsRealtime(1.29f);
                yield return Capture("ScrollUnroll");
                yield return new WaitForSecondsRealtime(1.25f);
                yield return Capture("ScrollStamp");
                yield return Click("AcceptRank");
                Check(!ReadShift().promotionPending && ReadShift().Slots == 5, "Promotion saved");
                yield break;
            }
            if (stage == "weekShop")
            {
                yield return Capture("NewWares");
                yield return Click("MarketBook");
                yield return Click("BookPrev");
                Check(Read("BookPage").Contains("3 / 3"), "Thirty charms");
                yield return Capture("LastPage");
                yield return Click("BookClose");
                yield return Click("Buy0");
                yield return new WaitForSecondsRealtime(.76f);
                Check(ReadShift().equipped[0] == 25, "Bought chain");
                yield return Capture("BoughtEcho");
                yield break;
            }
            if (stage == "weekForge")
            {
                yield return Capture("Market");
                yield return Click("Buy2");
                yield return new WaitForSecondsRealtime(.8f);
                yield return Click("Forge");
                yield return Capture("Smithy");
                yield return Click("Upgrade0");
                yield return new WaitForSecondsRealtime(.46f);
                yield return Click("Upgrade0");
                Check(Read("SmithWallet").Contains("11닢"), "Insufficient funds");
                yield return Capture("Upgraded");
                yield return Click("ForgeBack");
                yield return Click("Tomorrow");
                yield return new WaitForSecondsRealtime(1.5f);
                yield return SkipDailyTales();
                yield return Click("StartHauling");
                yield return Click("GearInfo");
                Check(Read("GearName0").Contains("1단계"), "Gear carries");
                yield return Click("ForgeBack");
                yield return MoveBottle(164, true);
                yield return MoveBottle(708, true);
                Check(Read("SoulCount").Contains("5 / 5"), "Five souls");
                yield return Capture("Five");
                yield return MoveBottle(708, false);
                yield return Press(Key.Space);
                Check(ReadShift().delivered == 5 && ReadShift().wallet == 11, "Five delivered");
                yield break;
            }
            if (stage == "weekLose" || stage == "weekFinal")
            {
                bool win = stage == "weekFinal";
                yield return Click("ConfirmReport");
                yield return new WaitForSecondsRealtime(win ? 3.24f : 2.99f);
                yield return Capture(win ? "GoldenGate" : "Blade");
                if (win) yield return Press(Key.Space);
                yield return new WaitForSecondsRealtime(win ? 1.65f : 2.72f);
                Check(Read("SentenceHeading") == (win ? "수석 차사 임명" : "참수"), "Final heading");
                Check(Read("Shortfall").Contains(win ? "720닢" : "1닢 부족"), "Final amount");
                yield return Capture(win ? "Victory" : "Execution");
                yield return Click("RestartShift");
                yield return new WaitForSecondsRealtime(3.4f);
                Check(Read("Speaker") == "강림차사" && ReadShift().day == 1 && ReadShift().wallet == 0, "Clean restart");
                yield break;
            }
            if (stage == "weekDraw")
            {
                yield return MoveBottle(164, true);
                yield return MoveBottle(844, false);
                Check(Read("Payout1").Contains("36명"), "36 preview");
                yield return Capture("Cork");
                yield return Click("SaveBottle");
                yield return new WaitForSecondsRealtime(1);
                Check(ReadShift().IsChoosing, "Choice saved");
                yield break;
            }
            if (stage != "weekResume")
            {
                yield return MoveBottle(164, true);
                yield return MoveBottle(844, false);
            }
            bool success = stage == "weekResume";
            Check(Read("Payout1").Contains(success || stage == "weekEmpty" ? "36명" : "10명"), "Cork prediction");
            yield return Capture(stage + "Choices");
            yield return Click("OpenBottle");
            yield return new WaitForSecondsRealtime(.55f);
            yield return Capture(stage + "Flight");
            yield return new WaitForSecondsRealtime(4.65f);
            var restored = ReadShift();
            int n = success ? 36 : stage == "weekEmpty" ? 0 : 2;
            Check(!restored.IsChoosing && restored.actionId == 2 && restored.delivered == 4 + n, "Final souls");
            Check(n == 0 ? restored.earnings == 12 : restored.earnings > 12, "Keep pay");
            yield return Capture(stage + "Paid");
        }

        // 검증 프로필의 공개된 판만 읽어, 가로로 드래그할 수 있는 구간 중 가장 큰 값을 고른다.
        private IEnumerator WorkFortnight()
        {
            var table = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            var planner = new HaulRules(table);
            int paidTotal = 0;
            yield return Click("Continue");
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.26f);
            int[] upgrades = { 1, 0, 2, 3, 1, 2, 0, 3 };
            int index = 0;
            for (int day = 1; day <= ShiftProgress.Days; day++)
            {
                for (int turn = 0; turn < 5; turn++)
                {
                    var before = ReadShift();
                    int best = -1, start = 0, end = 3;
                    for (int cell = 0; cell < 40; cell++)
                    {
                        if (cell % 8 + before.Capacity > 8) continue;
                        if (day == 1 && turn == 0 && cell != 0) continue;
                        planner.Prepare(before);
                        int last = cell + before.Capacity - 1;
                        planner.Sweep(HaulRules.X(cell), HaulRules.Y(cell), HaulRules.X(last), HaulRules.Y(last));
                        int pay = planner.Preview(before, before.equipped).Pay;
                        if (pay <= best) continue;
                        best = pay;
                        start = cell;
                        end = last;
                    }
                    yield return MoveBottle(HaulRules.X(start), true, false, HaulRules.Y(start));
                    if (turn == 0 && (day == 4 || day == 8 || day == 14))
                    {
                        yield return MoveBottle(HaulRules.X(end), true, false, HaulRules.Y(end));
                        yield return Capture("Lights" + day);
                    }
                    yield return MoveBottle(HaulRules.X(end), false, false, HaulRules.Y(end));
                    yield return Press(Key.Space);
                    var after = ReadShift();
                    Check(after.actionId == turn + 1 && after.earnings == before.earnings + best, "Actual drag " + day + "/" + turn);
                }
                var done = ReadShift();
                Debug.Log($"[Week] day={day} pay={done.earnings} quota={done.Quota} souls={done.delivered} gear={string.Join(",", done.gearLevels)}");
                Check(done.report == ReportStage.Review, "Met quota day " + day);
                if (done.report != ReportStage.Review) yield break;
                if (day == 7 || day == 14) yield return Capture("Due" + day);
                yield return new WaitForSecondsRealtime(.42f);
                yield return Click("ConfirmReport");
                paidTotal += done.Payment;
                if (day == ShiftProgress.Days)
                {
                    yield return new WaitForSecondsRealtime(4f);
                    Check(GameObject.Find("FirstCommand") != null, "Fourteenth day animation");
                    yield return Press(Key.Space);
                    yield return new WaitForSecondsRealtime(1.2f);
                    Check(ReadShift().IsCleared && ReadShift().TotalPaid == paidTotal, "Fourteen days paid");
                    Check(GameObject.Find("EnterMarket") == null && Read("SentenceHeading") == "수석 차사 임명", "End instead of market");
                    yield return Capture("FullWeek");
                    yield break;
                }
                yield return new WaitForSecondsRealtime(day == 1 ? 2.97f : 1.4f);
                if (day == 1)
                {
                    yield return Click("SkipStory");
                    yield return new WaitForSecondsRealtime(.6f);
                }
                yield return Click("EnterMarket");
                yield return new WaitForSecondsRealtime(.84f);
                if (day == 1) yield return Click("CloseMarketGuide");
                if (day == 2 || day == 4)
                {
                    yield return new WaitForSecondsRealtime(1.96f);
                    yield return Capture("Rank" + (day + 1));
                    Check(Read("PromotionReward").Contains(day == 2 ? "5칸" : "6칸"), "Promotion slots");
                    yield return Click("AcceptRank");
                }
                yield return Click("Forge");
                while (index < upgrades.Length)
                {
                    var market = ReadShift();
                    int id = upgrades[index];
                    if (market.wallet < table.gear[id].cost[market.gearLevels[id]]) break;
                    yield return Click("Upgrade" + id);
                    yield return new WaitForSecondsRealtime(.47f);
                    Check(ReadShift().gearLevels[id] > market.gearLevels[id], "Upgrade " + id);
                    index++;
                }
                yield return Click("ForgeBack");
                var goods = ReadShift();
                int[] priority = { 25, 26, 27, 28, 29, 30, 34, 35, 36, 37, 41, 1, 7, 8, 23, 24, 12, 5, 6 };
                if (day == 5 || day == 10) yield return Capture("Stall" + day);
                if (goods.equipped.Length < goods.Slots)
                {
                    foreach (int item in priority)
                    {
                        int pos = System.Array.IndexOf(goods.stock, item);
                        if (pos < 0 || goods.wallet < table.charms[item - 1].cost) continue;
                        yield return Click("Buy" + pos);
                        yield return new WaitForSecondsRealtime(.68f);
                        Check(System.Array.IndexOf(ReadShift().equipped, item) >= 0, "Purchase " + item);
                        break;
                    }
                }
                yield return Click("Tomorrow");
                yield return new WaitForSecondsRealtime(1.43f);
                yield return SkipDailyTales();
                yield return Capture("News" + (day + 1));
                yield return Click("StartHauling");
            }
        }
    }
}
#endif
