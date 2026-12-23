using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using AfterRiver.Saves;
using AfterRiver.Harvest;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController : MonoBehaviour
    {
        private enum Step { Crossing, Order, Landing, Ready, Drawing, Bottle, Paying, Popup, Paused, Report, Market, Sailing, Returning, Retry }
        private Step step;
        private Action returnToTitle, hideTitle;
        private GamePreferences Pref => service.Current.settings;
        private bool Motion => !Pref.reduceMotion;
        private bool Fade => Motion && Pref.transitions;
        private SaveService service;
        private ShiftProgress state;
        private FerryTable data;
        private HaulRules rules;
        private Haul result;
        private int[] charms = Array.Empty<int>();
        private int day = 1, hover, inputFrame;
        private bool preview, hasOrder;
        private bool IsFirstHaul => !preview && !service.Current.firstHaulComplete && state.actionId == 0;
        private string lastResult, lastFormula;
        private int lastLit;
        private float timer;
        private Vector2 previous;
        private CanvasGroup layer;
        private Canvas rootCanvas;
        private const string FirstHint = "왼쪽 위 달토끼를 누른 채 오른쪽으로 네 명을 잇고 놓으세요";
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
        private GameObject testOptions;
        private string savedResult, savedFormula;
        private int savedLit;
#endif
        public ShiftProgress NewBoard(bool tutorial)
        {
            // 새 출근 때만 시드를 고른다. 이어하기는 저장된 난수 상태를 그대로 쓴다.
            int seed = Guid.NewGuid().GetHashCode() & int.MaxValue;
            return rules.StartRun(seed, tutorial);
        }

        internal static ShiftController Create(Transform parent, Font gameFont, AudioSource sound, HarborOpening harbor, BlueLanternSkin skin)
        {
            var root = new GameObject("FirstShift", typeof(RectTransform), typeof(CanvasGroup));
            root.SetActive(false);
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(1280, 720);
            var view = root.AddComponent<ShiftController>();
            view.layer = root.GetComponent<CanvasGroup>();
            view.rootCanvas = parent.GetComponentInParent<Canvas>().rootCanvas;
            view.harbor = harbor;
            view.skin = skin;
            view.font = gameFont;
            view.data = JsonUtility.FromJson<FerryTable>(Resources.Load<TextAsset>("FirstShift/Ferry").text);
            view.rules = new HaulRules(view.data);
            view.marketRules = new MarketRules(view.data, view.rules);
            view.LoadSound(sound);
            return view;
        }

        public void Open(SaveService save, Action onReturn, Action hideMenu)
        {
            service = save;
            returnToTitle = onReturn;
            hideTitle = hideMenu;
            if (atlas == null)
            {
                for (int i = 0; i < soulPrices.Length; i++) soulPrices[i] = data.spirits[i].@base.ToString();
                BuildView();
            }
            HideReceipt();
            state = rules.RestoreBoard(save.Current.shifts[0]);
            day = state.day;
            preview = false;
            charms = state.equipped;
            ResetStall();
            lastResult = lastFormula = "";
            lastLit = 0;
            result = default;
            stamping = inked = credited = walletShown = false;
            sealDust.SetActive(false);
            hasOrder = state.orderPending;
            if (state.report == ReportStage.Market) marketRules.RestoreStock(state);
            retryPanel.SetActive(false);
            pausePanel.SetActive(false);
            ledger.gameObject.SetActive(false);
            reportRevision = save.Current.sequence;
            step = Step.Crossing;
            timer = 0;
            layer.alpha = 1;
            layer.interactable = false;
            gameObject.SetActive(true);
            SetSound();
            harbor.PlayScore(hasOrder || state.IsCleared ? HarborOpening.Score.Judgment : state.report == ReportStage.Market || state.merchantPending ?
                HarborOpening.Score.Market : HarborOpening.Score.River);
            if (Fade) Play(arrival, .4f);
            rules.Clear();
            ShowBoard();
            PrepareStory();
            if (state.briefingPending || NeedsDailyStory) PrepareDailyStory();
            UpdateCrossing(0);
        }

        private void Begin(bool skip = false)
        {
            if (step != Step.Order || Time.frameCount == inputFrame) return;
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) Play(seal, .25f);
            writing.Stop();
            var next = state.Copy();
            if (isDailyStory) next.dailyStoryRead = true;
            else if (isMerchant) next.merchantPending = false;
            else
            {
                next.orderPending = false;
                next.dailyStoryRead = skip;
            }
            if (!SaveProgress(next)) return;
            if (hasOrder)
            {
                // 명령을 먼저 저장해, 사연 도중 나가도 강림의 명령을 다시 듣지 않는다.
                hasOrder = false;
                harbor.PlayScore(HarborOpening.Score.River);
                if (NeedsDailyStory) PrepareDailyStory();
                if (isDailyStory) return;
            }
            step = Step.Landing;
            skipStory.SetActive(false);
            timer = 0;
            inputFrame = Time.frameCount;
            if (!Fade) UpdateLanding(1);
        }

        private void Exit()
        {
            if (step != Step.Bottle && step != Step.Ready && step != Step.Order && step != Step.Paused && step != Step.Report && step != Step.Market) return;
            writing.Stop();
            // 화면이 어두워질 때부터 강가의 곡을 줄인다. 중간에 같은 곡을 요청해도 재시작하지 않는다.
            harbor.PlayScore(HarborOpening.Score.Harbor);
            step = Step.Returning;
            layer.interactable = false;
            timer = 0;
            StopSound();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            if (timing != null)
            {
                timing.Begin();
                TickShift();
                timing.End();
                return;
            }
#endif
            TickShift();
        }

        private void TickShift()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            bool back = keys != null && keys.escapeKey.wasPressedThisFrame;
            bool enter = keys != null && keys.enterKey.wasPressedThisFrame;
            bool help = keys != null && keys.f1Key.wasPressedThisFrame;
            float dt = Time.unscaledDeltaTime;
            if (step == Step.Crossing)
            {
                UpdateCrossing(dt);
                return;
            }
            if (step == Step.Landing)
            {
                UpdateLanding(dt);
                return;
            }
            if (step == Step.Returning)
            {
                timer += dt;
                float progress = Fade ? Mathf.Clamp01(timer / .55f) : 1;
                Shade(progress);
                if (progress >= .5f && returnToTitle != null)
                {
                    contents.alpha = 0;
                    returnToTitle();
                    returnToTitle = null;
                }
                if (progress >= 1) gameObject.SetActive(false);
                return;
            }

            if (inputFrame == Time.frameCount) return;
            if (step == Step.Retry)
            {
                if (back) CancelHaul();
                else if (enter) RetryHaul();
                return;
            }
            if (smithy.activeSelf)
            {
                UpdateSmithy(dt);
                if (back) CloseSmithy();
                return;
            }
            if (promotion.activeSelf)
            {
                UpdatePromotion(dt);
                if (back || enter) ClosePromotion();
                return;
            }
            if (step == Step.Bottle)
            {
                if (back) Exit();
                return;
            }
            if (catalogue.activeSelf)
            {
                if (back || help) CloseCatalogue();
                return;
            }
            if (step == Step.Market || step == Step.Sailing)
            {
                UpdateMarket(dt, back);
                return;
            }
            if (briefing.activeSelf)
            {
                if (back || (enter && Pref.enterConfirm)) CloseBriefing();
                return;
            }
            if (step == Step.Order)
            {
                if (back) { Exit(); return; }
                AnimateConversation(dt);
                if ((enter && Pref.enterConfirm) || (keys != null && keys.spaceKey.wasPressedThisFrame))
                    AdvanceStory();
                return;
            }
            if (step == Step.Paused)
            {
                if (back) ResumeRiver();
                return;
            }
            if (step == Step.Report)
            {
                UpdateReport(dt, back, keys != null && keys.spaceKey.wasPressedThisFrame);
                return;
            }
            if (step == Step.Popup)
            {
                if (talePage.activeSelf)
                {
                    if (back || help) CloseTale();
                    return;
                }
                if (back || help) ClosePopup();
                return;
            }
            if (step == Step.Paying)
            {
                bool skip = (keys != null && keys.spaceKey.wasPressedThisFrame) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame);
                if (back || (result.Continues && mouse != null && mouse.rightButton.wasPressedThisFrame))
                    FinishPayment(true);
                else if (skip && result.Continues) ContinuePayment();
                else if (skip) FinishPayment(true);
                else UpdatePayment();
                return;
            }

            if (closing)
            {
                UpdateVerdict(dt, back, keys != null && keys.spaceKey.wasPressedThisFrame);
                return;
            }
            AnimateReceipt(dt);
            AnimateWater();
            // 좌클릭을 놓는 프레임에 우클릭이 겹쳐도 취소를 먼저 적용한다.
            bool cancelDrag = mouse != null && Pref.rightClickRecover &&
                (mouse.rightButton.wasPressedThisFrame || mouse.rightButton.isPressed);
            if (step == Step.Drawing && (back || cancelDrag))
            {
                Cancel();
                return;
            }
            if (step == Step.Ready)
            {
                if (back) { PauseRiver(); return; }
                if (help) { ShowPopup(2); return; }
                if (keys != null && Pref.numberKeys)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (!keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) continue;
                        ShowPopup(1, i);
                        return;
                    }
                }
            }
            if (mouse == null || state.actionId >= ShiftProgress.DailyAttempts) return;
            Camera camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                mouse.position.ReadValue(), camera, out Vector2 point)) return;
            point = new Vector2(point.x + 640, 360 - point.y);
            if (step == Step.Ready)
            {
                int index = HaulRules.Near(point.x, point.y);
                if (IsFirstHaul && index != 0) index = -1;
                // 놓은 자리에 새로 나타난 넋이 결과 안내를 바로 가리지 않게 한다.
                if (hover < 0 && reward.gameObject.activeSelf && mouse.delta.ReadValue() == Vector2.zero) index = -1;
                if (index != hover)
                {
                    if (hover >= 0)
                    {
                        ring[hover].enabled = false;
                        face[hover].rectTransform.localScale = Vector3.one;
                    }
                    hover = index;
                    if (IsFirstHaul || index < 0) ShowHint();
                    else
                    {
                        ring[index].enabled = true;
                        if (Motion) face[index].rectTransform.localScale = Vector3.one * 1.14f;
                        var info = data.spirits[state.souls[index]];
                        guide.text = info.name + (state.HasLights ? "   ·   " + Lights.Name(info.col) + "빛" : "") + "   ·   " + info.symbol + "   ·   기본 " + info.@base + "닢     " + info.rule;
                    }
                }
                if (cancelDrag || !mouse.leftButton.wasPressedThisFrame || point.y < 95 || point.y > 535 || point.x < 0 || point.x > 1280) return;
                if (IsFirstHaul && index != 0)
                {
                    guide.text = "왼쪽 위 고리가 있는 달토끼를 먼저 누르세요. 기회는 그대로입니다.";
                    return;
                }
                HideReceipt();
                fill.sizeDelta = new Vector2(262 * Mathf.Clamp01(state.earnings / (float)state.Quota), 5);
                if (preview) example.gameObject.SetActive(false);
                if (hover >= 0)
                {
                    ring[hover].enabled = false;
                    face[hover].rectTransform.localScale = Vector3.one;
                }
                previous = point;
                step = Step.Drawing;
                vessel.SetActive(true);
            }
            if (step == Step.Drawing)
            {
                Draw(point);
                if (step == Step.Drawing && (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)) Confirm();
            }
        }

        private void Draw(Vector2 point)
        {
            mouth.anchoredPosition = At(Mathf.Clamp(point.x + (state.HasLights ? 68 : 38), 24, 1256), Mathf.Clamp(point.y - 10, 94, 476));
            int was = rules.Count;
            if (rules.Sweep(previous.x, previous.y, point.x, point.y))
            {
                if (IsFirstHaul && !rules.FollowsFirstRoute())
                {
                    RetryFirstHaul();
                    return;
                }
                for (int i = was; i < rules.Count; i++)
                    Play(drops[i % drops.Length], .30f / Mathf.Sqrt(rules.Count - was));
                result = rules.Preview(state, charms);
                ShowHand();
                ShowEstimate();
                if (IsFirstHaul) GuideNextSoul();
                guide.text += Pref.rightClickRecover ? "   ·   우클릭 또는 Esc 취소" : "   ·   Esc 취소";
            }
            previous = point;
        }

        private void ShowHand()
        {
            for (int i = 0; i < rules.Count; i++)
            {
                int id = rules[i];
                ring[id].enabled = true;
                if (i == 0) continue;
                Vector2 from = At(HaulRules.X(rules[i - 1]), HaulRules.Y(rules[i - 1]));
                Vector2 to = At(HaulRules.X(id), HaulRules.Y(id));
                var seg = trail[i].rectTransform;
                seg.anchoredPosition = from;
                seg.sizeDelta = new Vector2((to - from).magnitude, 3);
                seg.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, to - from));
                trail[i].enabled = true;
            }
            guide.text = $"놓으면 {result.Pay}닢 인계";
            if (state.HasCork)
            {
                string action = state.repeatBottleChoice ? "자동 " + BottleAction : "마개 선택";
                guide.text = $"놓으면 {action}   ·   그대로 인계 시 {result.Pay}닢{(result.Continues ? " 이상" : "")}";
                if (state.repeatBottleChoice && state.lastBottleOpen) guide.text += $"   ·   실패 확률 {GearRules.FailurePercent}%";
            }
            count.text = $"직접 {rules.Count} / {rules.Limit}   ·   추가 {result.collected - rules.Count}명   ·   수당 +{result.allowance}닢";
            if (result.chains > 0 && !state.HasCork)
                guide.text = result.Continues ? $"놓으면 {result.chains}연쇄 이상   ·   최소 {result.Pay}닢   ·   조건이 맞으면 계속 인양" :
                    $"놓으면 {result.chains}연쇄   ·   주변 넋 +{result.collected - result.initial}명   ·   합계 {result.Pay}닢";
            subtotal.text = Formula(result.percent);
            details.text = "기본 " + result.principal + "닢    ·    물품 +" + result.percent + "%";
            for (int i = 0; i < charms.Length; i++)
            {
                knots[i].enabled = (result.lit & 1 << i) != 0;
                slotEdges[i].color = knots[i].enabled ? Gold : Color.clear;
                ShowCharmResult(i);
            }
        }

        private void ShowCharmResult(int i)
        {
            bool missed = (result.missed & (1 << i)) != 0;
            var item = data.charms[charms[i] - 1];
            slotValue[i].color = missed ? Danger : Mint;
            slotValue[i].text = missed ? $"품삯 -{item.loss}%" : (result.lit & (1 << i)) != 0 ? item.Effect : "조건 미달";
        }

        private string Formula(int percent) => result.Loss == 0 ?
            $"{result.Subtotal}닢 × {1 + percent / 100f:F2} = {result.PayAt(percent)}닢" :
            $"{(long)result.Subtotal * (100 + percent) / 100}닢 -{result.Loss}% = {result.PayAt(percent)}닢";

        private void RetryFirstHaul()
        {
            Cancel();
            guide.text = "왼쪽 위 토끼부터 네 명을 순서대로 이으세요. 기회는 그대로입니다.";
        }

        private void GuideNextSoul()
        {
            bool filled = rules.FinishedFirstRoute;
            nextSoul.enabled = !filled;
            if (filled)
            {
                example.gameObject.SetActive(false);
                guide.text = "네 명을 모두 담았습니다. 마우스를 놓으면 " + result.Pay + "닢을 받습니다.";
                return;
            }
            nextSoul.rectTransform.anchoredPosition = At(HaulRules.X(rules.Count), HaulRules.Y(rules.Count));
            guide.text = rules.Count + " / 4     ·     누른 채 오른쪽의 다음 고리까지 이으세요";
        }

        private void Confirm()
        {
            if (IsFirstHaul && !rules.FinishedFirstRoute)
            {
                RetryFirstHaul();
                return;
            }
            if (rules.Count == 0) { Cancel(); return; }
            if (!preview && state.HasCork)
            {
                // 자동 인계도 같은 추첨을 거치되 중간 확인 상태는 저장하지 않는다.
                var pending = rules.SealBottle(state);
                if (pending != null && state.repeatBottleChoice)
                {
                    var haul = rules.Choose(pending, state.lastBottleOpen);
                    if (rules.TryCommit(pending, haul, service)) return;
                }
                else if (SaveProgress(pending))
                {
                    ShowBottle();
                    return;
                }
                ShowRetry();
                return;
            }
            if (rules.TryCommit(state, result, preview ? null : service)) return;

            ShowRetry();
        }

        private void OnEnable()
        {
            rules.Committed += ShowPayment;
        }

        private void ShowPayment(ShiftProgress next, Haul committed)
        {
            state = next;
            reportRevision = service.Current.sequence;
            result = committed;
            firstFocus.gameObject.SetActive(false);
            example.gameObject.SetActive(false);
            lastFormula = Formula(result.percent);
            lastLit = result.lit;
            StartPayment();
        }

        private void Cancel()
        {
            result = default;
            ReturnToBoard();
            if (!IsFirstHaul) guide.text = "인양을 취소했습니다. 기회는 그대로입니다.";
        }

        private void ReturnToBoard()
        {
            inputFrame = Time.frameCount;
            step = Step.Ready;
            rules.Clear();
            ShowBoard();
        }

        private readonly string[] soulPrices = new string[12];

        private void SetSoul(int i, int id)
        {
            face[i].uvRect = Cell(id, 0);
            face[i].rectTransform.anchoredPosition = At(HaulRules.X(i), HaulRules.Y(i));
            face[i].rectTransform.localScale = Vector3.one;
            symbols[i].texture = marks[id % 3];
            var tint = state.HasLights ? MarkTint(Lights.Hue(id)) : MarkTint(id);
            lightTags[i].text = state.HasLights ? Lights.Name(id) : "";
            lightTags[i].color = Pref.highContrast ? Color.white : tint;
            symbols[i].color = state.HasLights || Pref.highContrast ? Color.white : tint;
            shine[i].color = tint;
            ring[i].enabled = false;
            ring[i].color = Gold;
            amounts[i].text = soulPrices[id];
            amounts[i].color = id >= 9 ? Gold : paper;
        }

        private void ShowBoard()
        {
            rules.Prepare(state);
            RefreshRepeatChoice();
            reportButton.gameObject.SetActive(!preview);
            bool guided = IsFirstHaul;
            firstFocus.gameObject.SetActive(guided);
            nextSoul.enabled = guided;
            nextSoul.rectTransform.anchoredPosition = At(HaulRules.X(0), HaulRules.Y(0));
            example.gameObject.SetActive(guided || (preview && state.actionId == 0));
            lessonPanel.SetActive(guided);
            for (int i = 0; i < slots.Length; i++) slots[i].gameObject.SetActive(!guided);
            ClearEstimate();
            HideReceipt();
            hover = -1;
            vessel.SetActive(false);
            foreach (var segment in trail) segment.enabled = false;
            trialHint.text = state.HasTrial ? $"{Trial.Name(day)}   /   직접 {Trial.Goal(day)}   ·   실패한 병만 -{Trial.Loss(day)}%" : "";
            trialHint.color = Gold;
            rank.text = preview ? "검수   ·   " + (day == 1 ? "수습" : day == ShiftProgress.FirstPromotionDay ? "정식" : "선임") + " " + charms.Length + "개" : $"{state.Rank} 차사   /   {day}일차";
            int goal = state.Quota;
            money.text = "오늘 품삯   " + state.earnings + " / " + goal + "닢";
            fill.sizeDelta = new Vector2(262 * Mathf.Clamp01((float)state.earnings / goal), 5);
            for (int i = 0; i < dots.Length; i++) dots[i].color = i < state.Remaining ? Gold : new Color32(69, 88, 101, 255);
            for (int i = 0; i < face.Length; i++)
            {
                SetSoul(i, state.souls[i]);
            }
            for (int i = 0; i < slots.Length; i++)
            {
                bool free = i < ShiftProgress.SlotsForDay(day);
                bool equipped = i < charms.Length;
                slotEdges[i].color = free ? Color.clear : new Color32(54, 46, 61, 255);
                if (!preview && ShiftProgress.IsPromotionDay(day) && state.actionId == 0 && i == state.Slots - 1) slotEdges[i].color = Mint;
                knots[i].enabled = equipped && lastResult.Length > 0 && (lastLit & (1 << i)) != 0;
                if (knots[i].enabled) slotEdges[i].color = Gold;
                charmImages[i].enabled = equipped;
                slotName[i].color = free ? paper : quiet;
                slotValue[i].color = free ? Mint : Gold;
                if (equipped)
                {
                    var c = data.charms[charms[i] - 1];
                    ShowCharm(charmImages[i], c);
                    charmImages[i].rectTransform.sizeDelta = c.pull > 0 ? new Vector2(38, 38) : new Vector2(48, 48);
                    slotName[i].text = c.name;
                    slotValue[i].text = c.Effect;
                }
                else
                {
                    slotName[i].text = free ? "빈 칸" : "봉인";
                    slotValue[i].text = free ? "물품 " + (i + 1) : (i == ShiftProgress.StartingSlots ? "정식 승진" : "선임 승진");
                }
            }
            count.text = "인계 " + state.delivered + "명    ·    물품 " + charms.Length + " / " + ShiftProgress.SlotsForDay(day);
            subtotal.text = state.actionId == 0 ? $"호리병   0 / {rules.Limit}" : lastResult.Length > 0 ? lastFormula : $"남은 인양 {state.Remaining}회";
            CheckVerdict();
            details.text = state.earnings >= goal ? "할당 달성   ·   순수입 +" + state.NetIncome + "닢" :
                "할당까지 " + (goal - state.earnings) + "닢";
            ShowHint();
        }

        private void ShowHint()
        {
            if (preview && state.actionId == 0)
            {
                guide.text = "연쇄 비교 전용   ·   왼쪽 위 초승달 넷을 쓸어 품삯을 비교하세요";
                return;
            }
            if (!preview && state.Shortfall == 0 && state.HasOffering)
            {
                guide.text = $"할당 달성   ·   천도금 {state.Offering}닢   ·   순수입 {state.NetIncome}닢   /   업무 보고 또는 추가 인양";
                return;
            }
            if (!preview && state.Shortfall == 0)
            {
                guide.text = state.Remaining == 0 ? "인양을 마쳤습니다. 위쪽의 업무 보고를 눌러 납부하세요." :
                    $"할당 달성   ·   남은 인양 {state.Remaining}회   ·   지금 업무 보고를 하거나 더 벌 수 있습니다.";
                return;
            }
            if (!preview && state.actionId == 0 && day > 1)
            {
                guide.text = "무늬는 섞어도 됩니다. 도감에서 오늘의 변화를, 장착 칸에서 물품 조건을 확인하세요.";
                return;
            }
            guide.text = state.Remaining == 0 ? "인양을 마쳤습니다" :
                lastResult.Length > 0 ? lastResult : IsFirstHaul ? FirstHint : $"영혼 위를 드래그하세요.  한 번에 {rules.Limit}명까지 담습니다.";
        }

        private int waterFrame = -1;
        private void AnimateWater()
        {
            if (!Motion) return;
            // 픽셀 움직임은 24장으로 제한하고 입력 판정은 매 프레임 유지한다.
            int frame = (int)(Time.unscaledTimeAsDouble * 24);
            if (waterFrame == frame) return;
            waterFrame = frame;
            for (int i = 0; i < waves.Length; i++)
            {
                float phase = Mathf.Repeat(Time.unscaledTime * .42f + i * .37f, 1);
                waves[i].rectTransform.sizeDelta = new Vector2(30 + 70 * phase, 8 + 11 * phase);
                waves[i].color = new Color(.45f, .86f, 1, .24f * Mathf.Sin(phase * Mathf.PI));
            }
            if (example.gameObject.activeSelf)
                example.anchoredPosition = At(640 + Mathf.Round(Mathf.Sin(Time.unscaledTime * 4) * 7), 360);
            for (int i = 0; i < face.Length; i++)
            {
                float t = Time.unscaledTime * 2.3f + i * 1.7f;
                float offset = Mathf.Round(3 * Mathf.Sin(t));
                face[i].rectTransform.anchoredPosition = At(HaulRules.X(i), HaulRules.Y(i) + offset);
            }
        }

        private void ShowPopup(int mode, int filter = -1)
        {
            if (step != Step.Ready || Time.frameCount == inputFrame) return;
            step = Step.Popup;
            inputFrame = Time.frameCount;
            talePage.SetActive(false);
            popup.SetActive(true);
            icons.SetActive(mode == 1);
            reviewBriefing.SetActive(mode == 1 && !preview && day >= 2);
            openItems.gameObject.SetActive(mode == 1);
            popupTitle.text = mode == 1 ? (preview ? "강가의 넋  ·  연쇄 비교" : day == 1 ? "첫날의 넋   ·   둘 다 초승달" : $"{day}일차의 넋   ·   무늬별 영혼") : mode == 2 ? "강림의 업무 지침" : "연쇄 비교   ·   저장과 분리된 검수";
            popupBody.text = mode == 3 ? "같은 첫 줄을 쓸어 담으며 품삯과 소리를 비교하세요.\n본편의 영혼, 인양 횟수, 명전은 변하지 않습니다.\n[본편 복귀]를 누르면 원래 강가로 돌아갑니다." :
                mode == 2 ? $"마우스 왼쪽 버튼으로 영혼을 쓸고 놓으세요. 한 병에 최대 {rules.Limit}명까지 담습니다.\n빛의 색과 무늬는 짝입니다. 다른 무늬도 함께 담을 수 있습니다.\n" +
                (IsFirstHaul ? "첫 인양은 왼쪽 위 네 명을 오른쪽으로 이으세요. 틀려도 기회는 줄지 않습니다." :
                    $"달토끼를 먼저 담으면 1닢이 추가됩니다. 하루 {ShiftProgress.DailyAttempts}회, 손을 놓으면 저장됩니다.") + "\n연쇄 물품은 방금 담은 넋을 보고 빈칸이 채워진 뒤 주변을 더 모읍니다. 조건이 맞는 한 반복합니다.\n\n업무 보고 시 오늘 품삯에서 " + state.Quota + "닢을 냅니다. 미달 보고는 참수로 이어집니다.\nEsc로 드래그 취소 또는 일시정지   ·   F1 도움말\n" +
                (Pref.numberKeys ? "1~3 무늬별 도감   ·   " : "") + (Pref.rightClickRecover ? "우클릭 취소   ·   " : "") + "Space 연출 넘기기" : "";
            for (int i = 0; i < 12; i++)
            {
                int id = i;
                var soul = data.spirits[id];
                bool available = preview || soul.firstDay <= day;
                bookIcons[i].enabled = available;
                bookIcons[i].uvRect = Cell(id, 0);
                bookNames[i].text = soul.name + (state.HasLights ? " · " + Lights.Name(id) : "") + " · " + soul.symbol + " · " + soul.@base + "닢";
                bookTips[i].text = soul.rule;
                bookNames[i].color = available && (filter < 0 || i % 3 == filter) ? Gold : quiet;
                if (!available)
                {
                    bookNames[i].text = soul.firstDay + "일차부터 등장";
                    bookTips[i].text = "봉인";
                }
            }
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            testOptions.SetActive(mode == 3);
#endif
        }

        private void ClosePopup()
        {
            popup.SetActive(false);
            step = Step.Ready;
            inputFrame = Time.frameCount;
        }

#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
        private void TryLoadout(int n)
        {
            if (!preview)
            {
                savedResult = lastResult;
                savedFormula = lastFormula;
                savedLit = lastLit;
            }
            int[] reference = { 1, 11, 6, 7, 8, 21 };
            preview = n >= 0;
            day = preview ? (n >= ShiftProgress.MaxSlots ? ShiftProgress.SecondPromotionDay : n > ShiftProgress.StartingSlots ? ShiftProgress.FirstPromotionDay : 1) : service.Current.shifts[0].day;
            charms = preview ? new ArraySegment<int>(reference, 0, n).ToArray() : service.Current.shifts[0].equipped;
            state = preview ? rules.StartComparison() : rules.RestoreBoard(service.Current.shifts[0]);
            lastResult = preview ? "" : savedResult;
            lastFormula = preview ? "" : savedFormula;
            lastLit = preview ? 0 : savedLit;
            ClosePopup();
            ShowBoard();
        }
#endif

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && step == Step.Drawing) Cancel();
        }
    }
}
