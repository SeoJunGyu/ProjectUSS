using System;

namespace AfterRiver.Saves
{
    public enum ReportStage { River, Review, Settled, Executed }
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
        public int[] souls = new int[40];

        public const int DailyAttempts = 5;
        public const int FirstQuota = 36;
        public bool IsExecuted => report == ReportStage.Executed ||
            (day == 1 && actionId == DailyAttempts && earnings < FirstQuota);
        public bool CanHaul => report == ReportStage.River && actionId < DailyAttempts;
        public int Remaining => DailyAttempts - actionId;
        public int Shortfall => Math.Max(0, FirstQuota - earnings);
        public int NetIncome => Math.Max(0, earnings - FirstQuota);
        public int OpeningBalance => report == ReportStage.Settled ? wallet - NetIncome : wallet;

        // 보고 직전의 스냅샷을 복사한다. 납부에는 오늘 품삯만 사용한다.
        public ShiftProgress NextReport(ReportCommand command)
        {
            if (day != 1 || IsExecuted || report == ReportStage.Settled) return null;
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
            if (day != 1 || randomState <= 0 || randomState == int.MaxValue || souls == null || souls.Length != 40 ||
                actionId < 0 || actionId > DailyAttempts || delivered < actionId ||
                delivered > actionId * 4 || earnings < delivered * 2 || earnings > delivered * 8)
            {
                return false;
            }

            if (wallet < 0 || (uint)report > (uint)ReportStage.Executed ||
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

        public ShiftProgress Copy()
        {
            var result = (ShiftProgress)MemberwiseClone();
            result.souls = (int[])souls.Clone();
            return result;
        }
    }
}
