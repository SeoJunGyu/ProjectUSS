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
        public int[] gearLevels = new int[5];
        public int[] bottle = Array.Empty<int>();
        public int uncorkRoll;
        public int previousDelivered;
        public bool promotionPending;
        public bool repeatBottleChoice;
        public bool lastBottleOpen;
        public bool dailyStoryRead;
        public int runId;
        public int[] souls = new int[40];

        public int Quota => QuotaForDay(day);
        public static int QuotaForDay(int day) => day switch
        {
            1 => FirstQuota, 2 => 56, 3 => 78, 4 => 98, 5 => 122, 6 => 150, 7 => 180,
            _ => throw new ArgumentOutOfRangeException(nameof(day))
        };
        private int RankDay => report == ReportStage.Market ? day + 1 : day;
        public string Rank => IsCleared ? "수석" : RankDay >= 5 ? "선임" : RankDay >= 3 ? "정식" : "수습";
        public int Slots => SlotsForDay(RankDay);
        public int Capacity => 4 + gearLevels[0];
        public bool IsChoosing => bottle.Length > 0;
        public bool IsCleared => day == 7 && report == ReportStage.Settled;
        public int TotalDelivered => previousDelivered + delivered;
        public int TotalPaid
        {
            get
            {
                int amount = 0;
                for (int d = 1; d < day; d++) amount += QuotaForDay(d);
                return amount + (report == ReportStage.Settled || report == ReportStage.Market ? Quota : 0);
            }
        }

        public const int DailyAttempts = 5;
        public const int FirstQuota = 36;
        public bool IsExecuted => report == ReportStage.Executed ||
            (actionId == DailyAttempts && earnings < Quota);
        public string ExecutionReason => !IsExecuted ? "" : Remaining == 0 ? "인양 기회 소진" :
            actionId == 0 ? "인양 없이 업무 보고" : "할당 미달 조기 보고";
        public bool CanHaul => report == ReportStage.River && actionId < DailyAttempts;
        public int Remaining => DailyAttempts - actionId;
        public int Shortfall => Math.Max(0, Quota - earnings);
        public int NetIncome => Math.Max(0, earnings - Quota);
        public int OpeningBalance => report == ReportStage.Settled ? wallet - NetIncome : wallet;

        // 보고 직전의 스냅샷을 복사한다. 납부에는 오늘 품삯만 사용한다.
        public ShiftProgress NextReport(ReportCommand command)
        {
            if (IsChoosing || IsExecuted || (report != ReportStage.River && report != ReportStage.Review)) return null;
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
        public const int ItemCount = 30;
        public const int MaxHaul = 36 + MaxSlots * 2 * 3;
        public const int StartingSlots = 4;
        public static int SlotsForPromotions(int count) =>
            StartingSlots + Math.Min(Math.Max(count, 0), MaxSlots - StartingSlots);
        public static int SlotsForDay(int dayNumber) =>
            SlotsForPromotions(dayNumber >= 5 ? 2 : dayNumber >= 3 ? 1 : 0);

        public bool IsValid()
        {
            if (runId <= 0 || day < 1 || day > 7 || randomState <= 0 || randomState == int.MaxValue || souls == null || souls.Length != 40 ||
                actionId < 0 || actionId > DailyAttempts || gearLevels == null || gearLevels.Length != 5 ||
                previousDelivered < 0 || previousDelivered > (day - 1) * DailyAttempts * MaxHaul || bottle == null || delivered < 0 ||
                (gearLevels[4] == 0 && delivered < actionId) || delivered > actionId * MaxHaul || earnings < delivered * 2 || earnings > delivered * (equipped != null && equipped.Length > 0 ? 22 : 8))
            {
                return false;
            }

            foreach (int level in gearLevels) if (level < 0 || level > 2) return false;
            int maxCount = Capacity + 2 * (gearLevels[1] + gearLevels[2] + gearLevels[3]);
            if (!ValidItems(equipped, Slots) || !ValidItems(stock, 6)) return false;
            int chainLimit = 0;
            foreach (int id in equipped) if (id >= 25) chainLimit += 6;
            // 장터에서는 오늘 사용했던 물품을 교체할 수 있다.
            if (report == ReportStage.Market) chainLimit = 36;
            if (delivered > actionId * (maxCount * (gearLevels[4] > 0 ? 2 : 1) + chainLimit)) return false;
            if (promotionPending && (report != ReportStage.Market || (day != 2 && day != 4))) return false;
            if (IsChoosing)
            {
                if (!CanHaul || briefingPending || orderPending || gearLevels[4] == 0 ||
                    bottle.Length > Capacity || uncorkRoll < 1 || uncorkRoll > 4) return false;
                for (int i = 0; i < bottle.Length; i++)
                    if ((uint)bottle[i] >= 40 || Array.IndexOf(bottle, bottle[i]) != i) return false;
            }
            else if (uncorkRoll != 0) return false;
            if (orderPending && (day != 1 || actionId != 0 || report != ReportStage.River)) return false;
            if (merchantPending && (day != 1 || report != ReportStage.Settled)) return false;
            if (tutorialRun && day != 1) return false;
            if (briefingPending && (day < 2 || actionId != 0 || report != ReportStage.River)) return false;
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
                if (id < 1 || id > ItemCount || (seen & (1 << id)) != 0) return false;
                seen |= 1 << id;
            }
            return true;
        }

        public ShiftProgress Copy()
        {
            var result = (ShiftProgress)MemberwiseClone();
            result.equipped = (int[])equipped.Clone();
            result.stock = (int[])stock.Clone();
            result.gearLevels = (int[])gearLevels.Clone();
            result.bottle = (int[])bottle.Clone();
            result.souls = (int[])souls.Clone();
            return result;
        }
    }
}
