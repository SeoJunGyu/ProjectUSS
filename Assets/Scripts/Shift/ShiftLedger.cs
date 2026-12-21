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
            taxSeal = Resources.Load<AudioClip>("FirstShift/TaxSeal");
            pausePanel = Overlay("PausePanel");
            var pause = Frame(pausePanel.transform, "Rest", 640, 360, 644, 314).transform;
            Label(pause, "RestTitle", "일시정지", 322, 54, 520, 30, Gold);
            pauseInfo = Label(pause, "RestInfo", "", 322, 142, 605, 19, paper, 102);
            ButtonAt(pause, "ShiftTitle", "저장 후 타이틀", 195, 247, 232, Exit);
            ButtonAt(pause, "ResumeRiver", "계속하기", 449, 247, 232, ResumeRiver);

            ledger = Overlay("DayReport").AddComponent<CanvasGroup>();
            var page = Frame(ledger.transform, "LedgerPage", 640, 360, 920, 596).transform;
            Box(page, "Spine", 24, 298, 6, 592, new Color32(126, 56, 48, 255));
            for (int i = 0; i < 6; i++) Box(page, "Thread", 20, 58 + i * 96, 34, 5, Gold);
            Label(page, "LedgerRank", "수습 차사   /   첫날", 159, 50, 224, 18, quiet);
            reportHeading = Label(page, "ReportHeading", "", 460, 50, 350, 33, Gold, 60);
            Label(page, "Office", "삼도천   ◆   인양소", 780, 50, 228, 18, quiet);
            RuleLine(page, 93);
            reportStats = Label(page, "ReportStats", "", 460, 129, 790, 20, paper);
            Box(page, "Divider", 470, 266, 2, 185, new Color32(73, 96, 100, 255));
            gross = AmountRow(page, "TodayGross", "오늘 품삯", 78, 195, paper);
            levy = AmountRow(page, "QuotaDue", "할당 납부", 78, 264, paper);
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
            RuleLine(page, 386);
            reportStatus = Label(page, "ReportStatus", "", 460, 423, 844, 23, Gold);
            reportNote = Label(page, "ReportNote", "", 460, 465, 850, 18, paper);
            confirmReport = ButtonAt(page, "ConfirmReport", "납부 확정", 231, 537, 208, ConfirmReport);
            payButton = confirmReport.transform.parent.gameObject;
            returnButton = ButtonAt(page, "CancelReport", "강가로 돌아가기", 693, 537, 208, CancelReport).transform.parent.gameObject;
            ButtonAt(page, "ReportTitle", "저장 후 타이틀", 462, 537, 208, Exit);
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
            pauseInfo.text = preview ? "연쇄 비교 중입니다. 본편 기록은 바뀌지 않습니다." :
                $"오늘 품삯 {state.earnings}닢    ·    남은 인양 {state.Remaining}회\n마지막으로 확정한 인양까지 저장했습니다.";
            pausePanel.SetActive(true);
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
                var warning = service.Error ?? "근무 기록을 다시 불러오세요.";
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
            reportTime = opening && Fade ? 0 : 1;
            ledger.alpha = reportTime;
            ledger.interactable = !opening || !Fade;
            stamping = false;
            sealMark.SetActive(settled);
            sealMark.transform.localScale = Vector3.one;
            reportHeading.text = settled ? "정산 완료" : "업무 보고";
            reportStats.text = $"인계 {state.delivered}명     /     인양 {state.actionId}회     /     남은 기회 {state.Remaining}회";
            gross.text = state.earnings + "닢";
            gross.rectTransform.anchoredPosition = opening && Fade ? At(168, -24) : GrossSlot;
            newBalance.transform.localScale = Vector3.one;
            levy.text = shortPay ? "납부 불가" : "-" + ShiftProgress.FirstQuota + "닢";
            levy.color = shortPay ? Danger : paper;
            takeHome.text = shortPay ? "—" : "+" + state.NetIncome + "닢";
            oldBalance.text = state.OpeningBalance + "닢";
            newBalance.text = shortPay ? "—" : ((long)state.OpeningBalance + state.NetIncome) + "닢";
            walletLabel.text = settled ? "현재 보유액" : "납부 후 보유액";
            payButton.SetActive(!settled);
            returnButton.SetActive(!settled);
            confirmReport.text = shortPay ? "참수 감수하고 보고" : ShiftProgress.FirstQuota + "닢 납부 확정";
            confirmReport.color = shortPay ? Danger : paper;
            reportStatus.color = shortPay ? Danger : Mint;
            if (settled)
            {
                reportStatus.text = $"납부 완료   ·   내일 할당 {data.quotas[1]}닢";
                reportNote.text = "첫날 근무를 마쳤습니다. 타이틀의 근무 장부에서 정산 내역을 확인하세요.";
            }
            else if (shortPay)
            {
                reportStatus.text = $"할당 {ShiftProgress.FirstQuota}닢에 {state.Shortfall}닢 부족   ·   지금 보고하면 참수됩니다";
                reportNote.text = "보유액으로는 납부할 수 없습니다. 강가로 돌아가 남은 기회를 사용하세요.";
            }
            else
            {
                reportStatus.text = state.Remaining > 0 ? $"지금 납부하면 남은 인양 {state.Remaining}회를 포기합니다" :
                    (state.earnings - result.Pay < ShiftProgress.FirstQuota && finalHaul && result.Pay > 0 ?
                        "마지막 인양으로 할당 달성" : "오늘 인양을 모두 마쳤습니다");
                reportNote.text = state.Remaining > 0 ? "더 인양해서 번 품삯은 전부 순수입에 더해집니다." :
                    "납부를 확정하면 순수입이 지갑에 들어갑니다.";
            }
        }

        private void CancelReport()
        {
            if (step != Step.Report || state.report != ReportStage.Review || inputFrame == Time.frameCount) return;
            if (!SaveReport(ReportCommand.Cancel)) return;
            ledger.gameObject.SetActive(false);
            Cancel();
        }

        private void ConfirmReport()
        {
            if (step != Step.Report || state.report != ReportStage.Review || inputFrame == Time.frameCount) return;
            if (!SaveReport(state.Shortfall > 0 ? ReportCommand.Surrender : ReportCommand.Pay)) return;
            if (state.IsExecuted)
            {
                ledger.gameObject.SetActive(false);
                Cancel();
                return;
            }
            // 확정은 이미 저장됐다. 이후에는 연출만 진행하며 이어하기에서 재생하지 않는다.
            reportTime = 0;
            stamping = true;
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
                Play(taxSeal, .48f);
                if (state.NetIncome > 0) Play(purse, .29f);
                DisplayReport(false);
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
                if (!back) return;
                if (state.report == ReportStage.Settled) Exit();
                else CancelReport();
                return;
            }
            if (skip || back) { DisplayReport(false); return; }
            if (!inked && reportTime >= .29f)
            {
                inked = true;
                levy.text = "-" + ShiftProgress.FirstQuota + "닢";
                sealMark.SetActive(true);
                Play(taxSeal, .48f);
            }
            if (inked)
            {
                float t = Mathf.Clamp01((reportTime - .29f) / .16f);
                sealMark.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1, Mathf.Sqrt(t));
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
