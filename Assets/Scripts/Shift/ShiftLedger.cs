using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private Transform reportButton;
        private GameObject pausePanel, sealMark, payButton, returnButton;
        private CanvasGroup ledger;
        private Text pauseInfo, reportHeading, reportStats, reportNote, reportStatus;
        private Text gross, levy, takeHome, oldBalance, newBalance, confirmReport, walletLabel;
        private AudioClip purse, taxSeal;
        private static readonly Vector2 GrossSlot = At(322, 195);
        private long reportRevision;
        private GameObject manualSave, retryPanel;
        private Text retryNote, manualLabel;
        private string RetryHint => service.IsReadOnly ? "타이틀에서 기록을 다시 읽으세요." :
            $"저장 실패 · 다시 시도하세요. 마지막 저장 {service.LastSave}";
        private const float StrikeAt = .29f;
        private readonly MaskableGraphic[] dust = new MaskableGraphic[32];
        private Texture2D dustCloud;
        private GameObject sealDust;
        private float reportTime;
        private bool stamping, inked, credited, walletShown;
        private Color Danger => UiTheme.Get(UiRole.Danger, new Color32(255, 141, 119, 255));

        private GameObject Overlay(string id)
        {
            var image = Box(transform, id, 640, 360, 1280, 720, new Color32(1, 7, 18, 202));
            image.raycastTarget = true;
            image.gameObject.SetActive(false);
            return image.gameObject;
        }

        private void BuildLedger()
        {
            purse = Resources.Load<AudioClip>("FirstShift/Purse");
            taxSeal = Resources.Load<AudioClip>("FirstShift/JudgmentStamp");
            pausePanel = Overlay("PausePanel");
            var pause = Window(pausePanel.transform, "Rest", 640, 360, 764, 350).transform;
            Label(pause, "RestTitle", "일시정지", 382, 54, 520, 30, Gold);
            pauseInfo = Label(pause, "RestInfo", "", 382, 154, 718, 19, paper, 136);
            manualLabel = ButtonAt(pause, "ManualSave", "지금 저장", 148, 274, 208, SaveManually);
            manualSave = manualLabel.transform.parent.gameObject;
            ButtonAt(pause, "ShiftTitle", "타이틀로", 382, 274, 208, Exit);
            ButtonAt(pause, "ResumeRiver", "계속하기", 616, 274, 208, ResumeRiver);

            retryPanel = Overlay("RetryPanel");
            var retry = Window(retryPanel.transform, "RetryFrame", 640, 360, 740, 296).transform;
            Label(retry, "RetryTitle", "인양을 기록하지 못했습니다", 370, 54, 650, 26, Gold);
            retryNote = Label(retry, "RetryNote", "", 370, 135, 694, 18, paper, 102);
            ButtonAt(retry, "RetryHaul", "다시 시도", 253, 234, 208, RetryHaul);
            ButtonAt(retry, "CancelHaul", "취소", 487, 234, 208, CancelHaul);

            ledger = Overlay("DayReport").AddComponent<CanvasGroup>();
            var page = Window(ledger.transform, "LedgerPage", 640, 360, 920, 596).transform;
            Box(page, "Spine", 24, 298, 6, 592, new Color32(126, 56, 48, 255));
            for (int i = 0; i < 6; i++) Box(page, "Thread", 20, 58 + i * 96, 34, 5, Gold);
            ledgerRank = Label(page, "LedgerRank", "수습 차사   /   첫날", 159, 50, 224, 18, quiet);
            reportHeading = Label(page, "ReportHeading", "", 460, 50, 350, 33, Gold, 60);
            Label(page, "Office", "삼도천   ◆   인양소", 780, 50, 228, 18, quiet);
            RuleLine(page, 93);
            reportStats = Label(page, "ReportStats", "", 460, 129, 790, 20, paper);
            Box(page, "Divider", 470, 266, 2, 185, new Color32(73, 96, 100, 255));
            gross = AmountRow(page, "TodayGross", "오늘 품삯", 78, 195, paper);
            levy = AmountRow(page, "QuotaDue", "오늘 납부", 78, 264, paper);
            takeHome = AmountRow(page, "NetPay", "순수입", 78, 334, Mint);
            oldBalance = AmountRow(page, "OpeningWallet", "기존 보유액", 511, 195, paper);
            walletLabel = Label(page, "WalletLabel", "납부 후 보유액", 599, 258, 187, 18, quiet);
            newBalance = Label(page, "ClosingWallet", "", 601, 315, 210, 32, Gold, 62);
            sealMark = Place(page, "PaidSeal", 789, 291, 104, 104).gameObject;
            var red = new Color32(168, 49, 38, 255);
            Box(sealMark.transform, "SealEdge", 52, 52, 104, 104, red);
            Box(sealMark.transform, "SealLine", 52, 52, 94, 94, paper);
            Box(sealMark.transform, "Cinnabar", 52, 52, 88, 88, red);
            Label(sealMark.transform, "Paid", "납 부\n완 료", 52, 51, 88, 23, Color.white, 88);
            sealDust = Place(page, "SealDust", 789, 291, 0, 0).gameObject;
            dustCloud = MakePixels("DustCloud", DustPixel);
            for (int i = 0; i < dust.Length; i++)
            {
                if (IsCloud(i))
                {
                    dust[i] = Art(sealDust.transform, dustCloud, 0, 0, 23 + i % 5 * 3, 18 + i % 7);
                    if (i % 3 == 1) ((RawImage)dust[i]).uvRect = new Rect(1, 0, -1, 1);
                }
                else dust[i] = Box(sealDust.transform, "Dust", 0, 0, 4, 4, paper);
            }
            sealDust.SetActive(false);
            RuleLine(page, 386);
            reportStatus = Label(page, "ReportStatus", "", 460, 423, 844, 23, Gold);
            reportNote = Label(page, "ReportNote", "", 460, 465, 850, 18, paper);
            confirmReport = ButtonAt(page, "ConfirmReport", "납부 확정", 231, 537, 208, ConfirmReport, true);
            payButton = confirmReport.transform.parent.gameObject;
            returnButton = ButtonAt(page, "CancelReport", "강가로 돌아가기", 693, 537, 208, CancelReport).transform.parent.gameObject;
            marketEntry = (RectTransform)ButtonAt(page, "EnterMarket", "장터로 이동", 344, 537, 208, EnterMarket, true).transform.parent;
            reportExit = (RectTransform)ButtonAt(page, "ReportTitle", "저장 후 타이틀", 462, 537, 208, Exit).transform.parent;
        }

        private void RuleLine(Transform page, int y)
        {
            Box(page, "Line", 468, y, 816, 2, new Color32(151, 117, 73, 255));
            Box(page, "Knot", 468, y, 10, 10, Gold).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private Text AmountRow(Transform page, string id, string caption, int x, int y, Color tint)
        {
            Label(page, id + "Label", caption, x + 72, y, 144, 20, quiet).alignment = TextAnchor.MiddleLeft;
            var amount = Label(page, id, "", x + 244, y, 198, 25, tint);
            amount.alignment = TextAnchor.MiddleRight;
            return amount;
        }

        private void PauseRiver()
        {
            if (step != Step.Ready || closing || inputFrame == Time.frameCount) return;
            step = Step.Paused;
            inputFrame = Time.frameCount;
            manualSave.SetActive(!preview);
            manualLabel.text = "지금 저장";
            pauseInfo.text = preview ? "연쇄 비교 중입니다. 본편 기록은 바뀌지 않습니다." :
                $"오늘 품삯 {state.earnings}닢    ·    남은 인양 {state.Remaining}회\n마지막 저장    {service.LastSave}\n확정한 인양까지 기록됩니다.";
            pausePanel.SetActive(true);
        }

        private void SaveManually()
        {
            if (step != Step.Paused || preview || inputFrame == Time.frameCount) return;
            inputFrame = Time.frameCount;
            bool success = service.SaveNow(reportRevision);
            if (success) reportRevision = service.Current.sequence;
            manualLabel.text = success ? "지금 저장" : "다시 시도";
            pauseInfo.text = (success ? "저장 완료" : service.Error) + "\n마지막 저장    " + service.LastSave;
        }

        private void ShowRetry()
        {
            step = Step.Retry;
            inputFrame = Time.frameCount;
            retryNote.text = service.Error + "\n마지막 저장    " + service.LastSave + "\n취소해도 인양 기회는 줄어들지 않습니다.";
            retryPanel.transform.SetAsLastSibling();
            retryPanel.SetActive(true);
        }

        private void RetryHaul()
        {
            if (step != Step.Retry || inputFrame == Time.frameCount) return;
            retryPanel.SetActive(false);
            step = Step.Drawing;
            Confirm();
        }

        private void CancelHaul()
        {
            if (step != Step.Retry || inputFrame == Time.frameCount) return;
            retryPanel.SetActive(false);
            Cancel();
        }

        private void ResumeRiver()
        {
            if (step != Step.Paused) return;
            pausePanel.SetActive(false);
            step = Step.Ready;
            inputFrame = Time.frameCount;
        }

        private bool SaveReport(ReportCommand command)
        {
            if (!service.TryReport(command, reportRevision))
            {
                var warning = RetryHint;
                if (step == Step.Report) reportNote.text = warning;
                else guide.text = warning;
                return false;
            }
            state = rules.RestoreBoard(service.Current.shifts[0]);
            reportRevision = service.Current.sequence;
            return true;
        }

        private void OpenReport()
        {
            if (step != Step.Ready || preview || closing || inputFrame == Time.frameCount) return;
            if (SaveReport(ReportCommand.Open)) DisplayReport(true);
        }

        private void DisplayReport(bool opening, bool finalHaul = false)
        {
            step = Step.Report;
            inputFrame = Time.frameCount;
            HideReceipt();
            ledger.gameObject.SetActive(true);
            bool settled = state.report == ReportStage.Settled;
            bool shortPay = state.Shortfall > 0;
            ledgerRank.text = $"{state.Rank} 차사   /   {day}일차";
            marketEntry.gameObject.SetActive(settled && day < state.LastDay && !state.merchantPending);
            reportExit.anchoredPosition = At(settled && day < state.LastDay ? 576 : 462, 537);
            reportTime = opening && Fade ? 0 : 1;
            ledger.alpha = reportTime;
            ledger.interactable = !opening || !Fade;
            stamping = false;
            sealDust.SetActive(false);
            reportExit.gameObject.SetActive(!state.merchantPending && !state.IsCleared);
            sealMark.SetActive(settled);
            ((RectTransform)sealMark.transform).anchoredPosition = At(789, 291);
            sealMark.transform.localScale = Vector3.one;
            reportHeading.text = settled ? "정산 완료" : "업무 보고";
            reportStats.text = $"인계 {state.delivered}명     /     인양 {state.actionId}회     /     남은 기회 {state.Remaining}회";
            if (state.longRun && day % 2 == 0)
                ledgerRank.text = $"{day}일차   /   제{day / 2}심";
            if (state.Offering > 0)
                reportStats.text = $"인계 {state.delivered}명   /   인양 {state.actionId}회   /   할당 {state.Quota}닢 + 천도금 {state.Offering}닢";
            gross.text = state.earnings + "닢";
            gross.rectTransform.anchoredPosition = opening && Fade ? At(168, -24) : GrossSlot;
            newBalance.transform.localScale = Vector3.one;
            levy.text = shortPay ? "납부 불가" : "-" + state.Payment + "닢";
            levy.color = shortPay ? Danger : paper;
            takeHome.text = shortPay ? "—" : "+" + state.NetIncome + "닢";
            oldBalance.text = state.OpeningBalance + "닢";
            newBalance.text = shortPay ? "—" : ((long)state.OpeningBalance + state.NetIncome) + "닢";
            walletLabel.text = settled ? "현재 보유액" : "납부 후 보유액";
            payButton.SetActive(!settled);
            returnButton.SetActive(!settled);
            confirmReport.text = shortPay ? "참수 감수하고 보고" : state.Payment + "닢 납부 확정";
            confirmReport.color = shortPay ? Danger : paper;
            reportStatus.color = shortPay ? Danger : Mint;
            if (settled)
            {
                reportStatus.text = day == state.LastDay ? "납부 완료" : $"납부 완료   ·   내일 할당 {state.Due(day + 1)}닢";
                reportNote.text = state.longRun && day % 2 == 0 && !state.IsCleared ?
                    $"제{day / 2}심 통과   ·   인장 {day / 2} / 7   ·   다음 심사는 {day + 2}일차입니다." :
                    state.IsCleared ? "마지막 할당을 채웠다. 저승문에서 강림이 기다린다." : state.merchantPending ? "나루 건너편에서 누군가 손짓한다." :
                    "남은 명전으로 장터에서 물품을 사면 다음 인양에 배율이 붙습니다.";
            }
            else if (shortPay)
            {
                reportStatus.text = $"할당 {state.Quota}닢에 {state.Shortfall}닢 부족   ·   지금 보고하면 참수됩니다";
                reportNote.text = "보유액으로는 납부할 수 없습니다. 강가로 돌아가 남은 기회를 사용하세요.";
            }
            else
            {
                reportStatus.text = state.Remaining > 0 ? $"지금 납부하면 남은 인양 {state.Remaining}회를 포기합니다" :
                    (state.earnings - result.Pay < state.Quota && finalHaul && result.Pay > 0 ?
                        "마지막 인양으로 할당 달성" : "오늘 인양을 모두 마쳤습니다");
                reportNote.text = state.HasOffering ? $"할당을 넘긴 {ShiftProgress.ExemptSurplus}닢까지는 내 몫입니다. 그보다 더 번 금액의 {ShiftProgress.OfferingPercent}%는 천도금으로 냅니다." : state.Remaining > 0 ? "더 인양해서 번 품삯은 전부 순수입에 더해집니다." :
                    "납부를 확정하면 순수입이 지갑에 들어갑니다.";
            }
        }

        private void CancelReport()
        {
            if (step != Step.Report || state.report != ReportStage.Review || inputFrame == Time.frameCount) return;
            if (!SaveReport(ReportCommand.Cancel)) return;
            ledger.gameObject.SetActive(false);
            ReturnToBoard();
        }

        private void ConfirmReport()
        {
            if (step != Step.Report || state.report != ReportStage.Review || inputFrame == Time.frameCount) return;
            if (!SaveReport(state.Shortfall > 0 ? ReportCommand.Surrender : ReportCommand.Pay)) return;
            if (state.IsExecuted)
            {
                ledger.gameObject.SetActive(false);
                ReturnToBoard();
                return;
            }
            // 확정은 이미 저장됐다. 이후에는 연출만 진행하며 이어하기에서 재생하지 않는다.
            reportTime = 0;
            stamping = true;
            reportExit.gameObject.SetActive(false);
            inked = credited = walletShown = false;
            ledger.alpha = 1;
            payButton.SetActive(false);
            returnButton.SetActive(false);
            reportHeading.text = "명부 정산";
            reportStatus.text = "품삯 확인   ·   납부 도장을 찍습니다";
            reportNote.text = "저장 완료     /     Space로 연출 넘기기";
            takeHome.text = newBalance.text = "···";
            levy.text = "";
            if (!Motion)
            {
                Play(taxSeal, .74f);
                if (state.NetIncome > 0) Play(purse, .29f);
                DisplayReport(false);
            }
        }

        private static bool IsCloud(int index) => (index / 4 + index) % 2 == 0;

        private static Color DustPixel(int x, int y)
        {
            int row = y / 4;
            int col = x / 4;
            bool inside = row switch
            {
                1 => col >= 1 && col < 6,
                2 => col < 7,
                3 => true,
                4 => col >= 1 && col < 7,
                5 => col >= 2 && col < 5,
                6 => col >= 3 && col < 5,
                _ => false
            };
            if (!inside) return Color.clear;
            return row <= 2 ? new Color32(170, 142, 117, 185) : Color.white;
        }

        private void ScatterDust(float age)
        {
            if (!sealDust.activeSelf) return;
            if (age >= .69f)
            {
                sealDust.SetActive(false);
                return;
            }
            // 장부 모서리와 금액을 가리지 않도록 도장 네 변에서만 짧게 퍼진다.
            for (int i = 0; i < dust.Length; i++)
            {
                bool puff = IsCloud(i);
                float t = Mathf.Clamp01(age / ((puff ? .54f : .29f) + i % 5 * .036f));
                float along = (i / 4 - 3.5f) * 12 + (i * 13 % 17 - 8);
                float spread = t * (2 - t);
                float r = 49 + spread * (16 + i * 5 % 9 * 4);
                float x = (i % 4 < 2 ? r : along * (1 + spread * .6f)) * (i % 2 == 0 ? 1 : -1);
                float y = (i % 4 < 2 ? along * (1 + spread * .6f) : r * .86f) * (i % 2 == 0 ? 1 : -1);
                x += (i % 5 - 2) * 6 * t;
                y += puff ? -18 * t * t : 38 * t * t - 18 * t;
                var part = dust[i];
                part.rectTransform.anchoredPosition = At(Mathf.Round(x), Mathf.Round(y));
                part.rectTransform.localScale = Vector3.one * (puff ? .7f + t * 1.32f : 1.3f - t);
                Color color = puff ? new Color32(226, 206, 166, 174) : new Color32(255, 211, 140, 246);
                color.a *= 1 - Mathf.SmoothStep(0, 1, t);
                part.color = color;
            }
        }

        private void UpdateReport(float dt, bool back, bool skip)
        {
            reportTime += dt;
            if (!stamping)
            {
                ledger.alpha = Mathf.Clamp01(reportTime / .23f);
                if (!ledger.interactable)
                {
                    float progress = Mathf.SmoothStep(0, 1, reportTime / .31f);
                    gross.rectTransform.anchoredPosition = Vector2.Lerp(At(168, -24), GrossSlot, progress);
                    if (reportTime >= .31f) ledger.interactable = true;
                }
                if (state.IsCleared)
                {
                    if (reportTime < (Motion ? 1.8f : 1)) return;
                    step = Step.Ready;
                    CheckVerdict();
                    return;
                }
                if (state.merchantPending)
                {
                    if (reportTime >= (Motion ? 1.85f : 1)) CallMerchant();
                    return;
                }
                if (!back) return;
                if (state.report == ReportStage.Settled) Exit();
                else CancelReport();
                return;
            }
            if (skip || back) { DisplayReport(false); return; }
            if (!inked && reportTime >= .09f)
            {
                float drop = Mathf.Clamp01((reportTime - .09f) / (StrikeAt - .09f));
                float height = 1 - drop * drop;
                sealMark.SetActive(true);
                sealMark.transform.localScale = Vector3.one * (1 + height * .55f);
                ((RectTransform)sealMark.transform).anchoredPosition = At(789, 291 - 38 * height);
            }
            if (!inked && reportTime >= StrikeAt)
            {
                inked = true;
                levy.text = "-" + state.Payment + "닢";
                sealDust.SetActive(true);
                Play(taxSeal, .74f);
            }
            if (inked)
            {
                float age = reportTime - StrikeAt;
                float rebound = Mathf.Clamp01(age / .13f);
                sealMark.transform.localScale = Vector3.one * (1 - .09f * Mathf.Sin(rebound * Mathf.PI * 2) * (1 - rebound));
                ScatterDust(age);
            }
            if (!credited && reportTime >= .71f)
            {
                credited = true;
                takeHome.text = "+" + state.NetIncome + "닢";
                reportStatus.text = "납부 완료   ·   순수입을 지갑에 넣습니다";
            }
            if (reportTime < .96f) return;
            if (!walletShown)
            {
                walletShown = true;
                newBalance.text = state.wallet + "닢";
                if (state.NetIncome > 0) Play(purse, .36f);
            }
            float pulse = Mathf.Clamp01((reportTime - .96f) / .28f);
            newBalance.transform.localScale = Vector3.one * (1 + .12f * Mathf.Sin(pulse * Mathf.PI));
            if (pulse >= 1) DisplayReport(false);
        }
    }
}
