using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private CanvasGroup finalStage, recordPanel;
        private Image lastReaper, horizon;
        private RawImage slash;
        private Texture2D bladeTrail;
        private RawImage aura, judge;
        private Text decree, endingRank, nextRunHint;
        private readonly RawImage[] ashes = new RawImage[26];
        private float endingTime;
        private bool cut;

        private void BuildVerdict()
        {
            verdict = Overlay("Sentence");
            finalStage = verdict.AddComponent<CanvasGroup>();
            var stage = verdict.transform;
            Art(stage, Resources.Load<Texture2D>("FirstShift/MoonGate"), 640, 360, 1280, 720);
            horizon = Box(stage, "Veil", 640, 360, 1280, 720, Color.black);
            aura = Art(stage, halo, 640, 290, 490, 420);
            judge = Art(stage, magistrate, 640, 244, 280, 308);
            lastReaper = Box(stage, "LastReaper", 640, 340, 160, 200, Color.white);
            for (int i = 0; i < ashes.Length; i++)
                ashes[i] = Art(stage, marks[i % 3], 640, 300, 12, 12);
            bladeTrail = CreateBladeTrail();
            slash = Art(stage, bladeTrail, 640, 378, 2, 112);
            slash.rectTransform.localRotation = Quaternion.Euler(0, 0, 13);
            decree = Label(stage, "Decree", "", 640, 72, 1170, 25, Gold, 64);
            recordPanel = Window(stage, "Record", 640, 506, 872, 388).gameObject.AddComponent<CanvasGroup>();
            var panel = recordPanel.transform;
            endingRank = Label(panel, "SentenceHeading", "", 436, 62, 760, 44, Gold, 84);
            Box(panel, "Rule", 436, 114, 760, 2, new Color32(150, 110, 69, 255));
            deficit = Label(panel, "Shortfall", "", 436, 179, 820, 21, paper, 118);
            nextRunHint = Label(panel, "NextRunHint", "", 436, 255, 828, 18, Mint, 52);
            Label(panel, "RunReset", "다시 출근하면 첫날부터 시작합니다. 명전·장비·물품은 초기화됩니다.", 436, 353, 842, 16, quiet);
            ButtonAt(panel, "RestartShift", "다시 출근", 284, 304, 256, RestartShift);
            ButtonAt(panel, "LeaveVerdict", "타이틀로", 588, 304, 256, Exit);
            replayOrder = ButtonAt(stage, "ReplayEnding", "다시 보기", 1142, 42, 180, StartFirstCommand).transform.parent.gameObject;
            verdict.SetActive(false);
        }

        // 칼끝으로 갈수록 가늘어지는 잔광을 한 번 만들어 재출근 때도 사용한다.
        private static Texture2D CreateBladeTrail()
        {
            const int width = 272, height = 28;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "BladeFlash", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float u = x / (width - 1f);
                float arc = 4 * u * (1 - u);
                float center = 5 + 10 * arc;
                for (int y = 0; y < height; y++)
                {
                    float d = y - center;
                    float depth = Mathf.Abs(d) / Mathf.Max(.01f, arc);
                    if (depth < 1.08f) pixels[y * width + x] = new Color32(255, 252, 217, 255);
                    else if (depth < 2.2f) pixels[y * width + x] = new Color32(255, 128, 62, 220);
                    else if (Mathf.Abs(d - 6 * arc) < .55f * arc && u < .76f)
                        pixels[y * width + x] = new Color32(255, 184, 87, 180);
                    else if (depth < 7) pixels[y * width + x] = new Color32(250, 44, 22, (byte)(125 - depth * 17));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void CheckVerdict()
        {
            closing = !preview && (state.IsExecuted || state.IsCleared);
            verdict.SetActive(closing);
            if (!closing) return;
            recordPanel.gameObject.SetActive(true);
            replayOrder.SetActive(false);
            decree.enabled = true;
            decree.color = Gold;
            HideReceipt();
            bool win = state.IsCleared;
            endingTime = 0;
            cut = false;
            judge.uvRect = new Rect(0, 0, .125f, 1);
            endingRank.text = win ? "수석 차사 임명" : "참수";
            endingRank.color = win ? Gold : Danger;
            decree.text = win ? "" : "강림차사    「 한 닢이라도 모자라면 목을 벤다고 했을 터. 」";
            string totals = $"누적 인계 {state.TotalDelivered}명   ·   납부 {state.TotalPaid}닢   ·   잔액 {state.wallet}닢";
            deficit.text = win ?
                $"{state.LastDay}일 완주   ·   마지막 순수입 {state.NetIncome}닢\n{totals}\n무진은 강을 건넜다. 명부에 남은 당신의 이름은 강림이다." :
                $"{day}일차   ·   {state.ExecutionReason}   ·   {state.Shortfall}닢 부족\n오늘 품삯 {state.earnings} / {state.Quota}닢   ·   인양 {state.actionId} / {ShiftProgress.DailyAttempts}회\n{totals}";
            nextRunHint.text = win ? "다음 출근에는 강가의 넋과 첫 장터의 뒤 세 물품이 달라집니다." :
                state.Remaining > 0 ? $"남은 인양 {state.Remaining}회   ·   다음에는 오늘 할당을 채운 뒤 보고하세요." :
                "한 병에 넋을 가득 담고, 놓기 전에 예상 품삯을 확인하세요.";
            if (win)
            {
                StartFirstCommand();
                return;
            }
            harbor.PlayScore(HarborOpening.Score.Silence);
            Play(lastBell, .68f);
            UpdateVerdict(0, false, false);
        }

        private void UpdateVerdict(float dt, bool back, bool skip)
        {
            if (playingOrder)
            {
                if (skip || back) SkipEnding();
                else UpdateFirstCommand(dt);
                return;
            }
            if (back && recordPanel.interactable) { Exit(); return; }
            if (state.IsCleared)
            {
                ShowLastRecord(dt);
                return;
            }

            const float end = 6.1f;
            if (endingTime >= end) return;
            endingTime += dt;
            if (skip || back || !Motion) endingTime = Mathf.Max(endingTime, end);
            // 판결을 읽을 시간, 칼날과 사라지는 잔광, 결과 장부 순서로 나눈다.
            float t = endingTime;
            const float cutAt = 2.8f;
            finalStage.alpha = Fade ? Mathf.SmoothStep(0, 1, t / .58f) : 1;
            float reveal = Mathf.SmoothStep(0, 1, (t - 4.48f) / 1.04f);
            recordPanel.alpha = reveal;
            recordPanel.interactable = reveal >= 1;
            recordPanel.transform.localScale = Vector3.one * (.94f + .06f * reveal);
            float strike = Mathf.Clamp01((t - cutAt) / .86f);
            if (!cut && t >= cutAt)
            {
                cut = true;
                if (t < cutAt + .6f) Play(parting, .74f);
            }
            float flash = Mathf.Sin(strike * Mathf.PI);
            slash.enabled = flash > 0 && Motion;
            if (slash.enabled)
            {
                slash.rectTransform.sizeDelta = new Vector2(1120 * Mathf.Sqrt(strike), 112);
                slash.rectTransform.anchoredPosition = At(640, 378 - 42 * (strike - .5f));
                slash.color = new Color(1, 1, 1, flash);
            }
            float dark = Mathf.SmoothStep(0, 1, (t - cutAt - .28f) / 1.18f);
            horizon.color = new Color(.022f, .019f, .065f, .4f + dark * .41f);
            judge.enabled = lastReaper.enabled = true;
            judge.color = new Color(1, 1, 1, .85f - .25f * dark);
            float watch = Motion ? Mathf.SmoothStep(0, 1, t / cutAt) : 0;
            judge.rectTransform.anchoredPosition = At(640, 236 - 38 * reveal + 14 * watch);
            judge.rectTransform.localScale = Vector3.one * (1 + .13f * watch * (1 - dark));
            int frame = Motion ? (int)(t * 6) % poses.Length : 0;
            lastReaper.sprite = poses[frame];
            lastReaper.color = new Color(1, 1, 1, 1 - dark);
            lastReaper.rectTransform.anchoredPosition = At(640, 370);
            aura.color = new Color(1, .16f, .05f, .46f * (1 - dark));
            aura.rectTransform.anchoredPosition = At(640, 350);
            for (int i = 0; i < ashes.Length; i++)
            {
                float u = Motion ? Mathf.Clamp01((t - cutAt - .25f - i % 4 * .06f) / (1.04f + i % 5 * .18f)) : 1;
                var spark = ashes[i];
                spark.enabled = u > 0 && u < 1;
                if (!spark.enabled) continue;
                float spread = (i % 2 == 0 ? -1 : 1) * (56 + i * 41 % 460);
                spark.rectTransform.anchoredPosition = At(640 + spread * Mathf.Sqrt(u), 321 - (i * 79 % 298) * u + 100 * u * u);
                spark.color = Color.Lerp(Danger, Color.clear, u);
            }
        }

        private void RestartShift()
        {
            if (!closing || !recordPanel.interactable || inputFrame == Time.frameCount) return;
            var next = NewBoard(!service.Current.firstHaulComplete);
            if (!SaveProgress(next)) return;
            StopSound();
            Open(service, returnToTitle, null);
        }
    }
}
