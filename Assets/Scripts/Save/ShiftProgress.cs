using System;

namespace AfterRiver.Saves
{
    public enum ReportStage { River, Review, Settled, Executed, Market }
    public enum ReportCommand { Open, Cancel, Pay, Surrender }

    [Serializable]
    public sealed class ShiftProgress
    {
        public int actionId;
        public int day = 1;
        public int earnings;
        public int delivered;
        public int randomState;
        public int wallet;
        public ReportStage report;
        public int[] equipped = Array.Empty<int>();
        public int[] stock = Array.Empty<int>();
        public bool restocked;
        public bool briefingPending;
        // 첫 인양을 마친 뒤에도 같은 출근의 장터 안내는 남겨 둔다.
        public bool tutorialRun;
        public bool orderPending;
        public bool merchantPending;
        public int[] souls = new int[40];

        public int Quota => QuotaForDay(day);
        public static int QuotaForDay(int day) => day switch
        {
            1 => FirstQuota, 2 => 56, 3 => 78, 4 => 98, 5 => 122, 6 => 150, 7 => 180,
            _ => throw new ArgumentOutOfRangeException(nameof(day))
        };
        public string Rank => day >= 5 ? "선임" : day >= 3 ? "정식" : "수습";

        public const int DailyAttempts = 5;
        public const int FirstQuota = 36;
        public bool IsExecuted => report == ReportStage.Executed ||
            (actionId == DailyAttempts && earnings < Quota);
        public bool CanHaul => report == ReportStage.River && actionId < DailyAttempts;
        public int Remaining => DailyAttempts - actionId;
        public int Shortfall => Math.Max(0, Quota - earnings);
        public int NetIncome => Math.Max(0, earnings - Quota);
        public int OpeningBalance => report == ReportStage.Settled ? wallet - NetIncome : wallet;

        // 보고 직전의 스냅샷을 복사한다. 납부에는 오늘 품삯만 사용한다.
        public ShiftProgress NextReport(ReportCommand command)
        {
            if (IsExecuted || (report != ReportStage.River && report != ReportStage.Review)) return null;
            var next = Copy();
            if (report == ReportStage.River)
            {
                if (command != ReportCommand.Open) return null;
                next.report = ReportStage.Review;
                return next;
            }
            if (report != ReportStage.Review) return null;
            if (command == ReportCommand.Cancel)
                next.report = ReportStage.River;
            else if (command == ReportCommand.Surrender && Shortfall > 0)
                next.report = ReportStage.Executed;
            else if (command == ReportCommand.Pay && Shortfall == 0 && wallet <= int.MaxValue - NetIncome)
            {
                next.wallet += NetIncome;
                next.report = ReportStage.Settled;
                next.merchantPending = day == 1;
            }
            else return null;
            return next;
        }

        public const int MaxSlots = 6;
        public const int StartingSlots = 4;
        public static int SlotsForPromotions(int count) =>
            StartingSlots + Math.Min(Math.Max(count, 0), MaxSlots - StartingSlots);
        public static int SlotsForDay(int dayNumber) =>
            SlotsForPromotions(dayNumber >= 5 ? 2 : dayNumber >= 3 ? 1 : 0);

        public bool IsValid()
        {
            if (day < 1 || day > 7 || randomState <= 0 || randomState == int.MaxValue || souls == null || souls.Length != 40 ||
                actionId < 0 || actionId > DailyAttempts || delivered < actionId ||
                delivered > actionId * 4 || earnings < delivered * 2 || earnings > delivered * (equipped != null && equipped.Length > 0 ? 22 : 8))
            {
                return false;
            }

            if (orderPending && (day != 1 || actionId != 0 || report != ReportStage.River)) return false;
            if (merchantPending && (day != 1 || report != ReportStage.Settled)) return false;
            if (tutorialRun && day != 1) return false;
            if (briefingPending && (day != 2 || actionId != 0 || report != ReportStage.River)) return false;
            if (!ValidItems(equipped, SlotsForDay(day)) || !ValidItems(stock, 6)) return false;
            if (report == ReportStage.Market)
            {
                if (stock.Length != 6 || Shortfall > 0 || day >= 7) return false;
            }
            else if (stock.Length != 0 || restocked) return false;

            if (wallet < 0 || (uint)report > (uint)ReportStage.Market ||
                (report == ReportStage.Executed && Shortfall == 0) ||
                (report == ReportStage.Review && IsExecuted) ||
                (report == ReportStage.Settled && (Shortfall != 0 || wallet < NetIncome))) return false;

            foreach (int id in souls)
            {
                if (id < 0 || id >= 12)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ValidItems(int[] items, int limit)
        {
            if (items == null || items.Length > limit) return false;
            int seen = 0;
            foreach (int id in items)
            {
                if (id < 1 || id > 24 || (seen & (1 << id)) != 0) return false;
                seen |= 1 << id;
            }
            return true;
        }

        public ShiftProgress Copy()
        {
            var result = (ShiftProgress)MemberwiseClone();
            result.equipped = (int[])equipped.Clone();
            result.stock = (int[])stock.Clone();
            result.souls = (int[])souls.Clone();
            return result;
        }
    }
}
