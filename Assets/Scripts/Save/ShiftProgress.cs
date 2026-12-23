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
        public int[] gearLevels = new int[GearRules.Count];
        public int[] bottle = Array.Empty<int>();
        public int uncorkRoll;
        public int previousDelivered;
        public bool promotionPending;
        public bool repeatBottleChoice;
        public bool lastBottleOpen;
        public bool dailyStoryRead;
        public int runId;
        public int[] souls = new int[BoardSize];

        // 이전 세이브에는 longRun이 없으므로 기존 7일 계약과 납부액을 그대로 유지한다.
        public bool longRun;
        // 판 크기는 저장된 영혼 배열의 길이와 드래그 판정에 함께 사용한다.
        public const int BoardColumns = 8;
        public const int BoardRows = 5;
        public const int BoardSize = BoardColumns * BoardRows;
        public const int StockSize = 6;
        public const int LegacyDays = 7;
        public const int Days = 14;
        public const int LightsDay = 4;
        public const int FirstPromotionDay = 3;
        public const int SecondPromotionDay = 5;
        public const int FirstTrialDay = 5;
        public const int FirstOfferingDay = 5;
        public const int ExemptSurplus = 80;
        public const int OfferingPercent = 80;
        public const int MinBasePay = 2;
        public const int MaxBasePay = 8;

        // 물품 보너스를 포함한 저장 검증용 1인당 품삯 상한.
        private const int MaxLongRunPay = 28;
        private const int MaxLegacyPay = 22;
        private int MaxPayPerSoul => equipped == null || equipped.Length == 0
            ? MaxBasePay
            : longRun ? MaxLongRunPay : MaxLegacyPay;

        public int LastDay => longRun ? Days : LegacyDays;
        public bool HasLights => longRun && day >= LightsDay;
        public bool HasTrial => longRun && day >= FirstTrialDay;
        public bool HasOffering => longRun && day >= FirstOfferingDay;
        public bool HasCork => gearLevels[GearRules.CorkIndex] > 0;
        public bool ProtectsHalf => gearLevels[GearRules.CorkIndex] == GearRules.MaxLevel;
        public static bool IsPromotionDay(int number) => number == FirstPromotionDay || number == SecondPromotionDay;
        public int Quota => Due(day);
        public int Due(int number) => longRun ? QuotaForDay(number) : LegacyQuota(number);
        private static readonly int[] dues = { FirstQuota, 56, 82, 110, 145, 185, 235, 290, 345, 405, 470, 530, 585, 640 };

        public static int QuotaForDay(int day)
        {
            if (day < 1 || day > Days) throw new ArgumentOutOfRangeException(nameof(day));
            return dues[day - 1];
        }

        private static int LegacyQuota(int day) => day switch
        {
            1 => FirstQuota, 2 => 56, 3 => 78, 4 => 98, 5 => 122, 6 => 150, 7 => 180,
            _ => throw new ArgumentOutOfRangeException(nameof(day))
        };
        private int RankDay => report == ReportStage.Market ? day + 1 : day;
        public string Rank => IsCleared ? "수석" : RankDay >= SecondPromotionDay ? "선임" : RankDay >= FirstPromotionDay ? "정식" : "수습";
        public int Slots => SlotsForDay(RankDay);
        public int Capacity => GearRules.BaseCapacity + gearLevels[GearRules.CapacityIndex];
        public bool IsChoosing => bottle.Length > 0;
        public bool IsCleared => day == LastDay && report == ReportStage.Settled;
        public int TotalDelivered => previousDelivered + delivered;
        public int TotalPaid
        {
            get
            {
                int amount = offered;
                for (int d = 1; d < day; d++) amount += Due(d);
                return amount + (report == ReportStage.Settled || report == ReportStage.Market ? Payment : 0);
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
        public int offered;
        public int Surplus => Math.Max(0, earnings - Quota);
        public int Offering => HasOffering ? (int)(Math.Max(0L, Surplus - ExemptSurplus) * OfferingPercent / 100) : 0;
        public int Payment => Quota + Offering;
        public int NetIncome => Surplus - Offering;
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
        public const int ItemCount = 42;
        public const int StartingSlots = 4;
        public static int SlotsForPromotions(int count) =>
            StartingSlots + Math.Min(Math.Max(count, 0), MaxSlots - StartingSlots);
        public static int SlotsForDay(int dayNumber) =>
            SlotsForPromotions(dayNumber >= SecondPromotionDay ? 2 : dayNumber >= FirstPromotionDay ? 1 : 0);

        public bool IsValid()
        {
            if (day < 1 || day > LastDay) return false;
            if (offered < 0 || offered > (longRun && day > FirstOfferingDay ? (long)previousDelivered * MaxLongRunPay : 0)) return false;
            if (runId <= 0 || randomState <= 0 || randomState == int.MaxValue || souls == null || souls.Length != BoardSize ||
                actionId < 0 || actionId > DailyAttempts || gearLevels == null || gearLevels.Length != GearRules.Count ||
                previousDelivered < 0 || (day == 1 && previousDelivered != 0) || previousDelivered + (long)delivered > int.MaxValue || bottle == null || delivered < 0 ||
                (!HasCork && delivered < actionId) || (actionId == 0 && delivered != 0) ||
                earnings < (HasTrial ? 0 : (long)delivered * MinBasePay) || earnings > (long)delivered * MaxPayPerSoul)
            {
                return false;
            }

            foreach (int level in gearLevels) if (level < 0 || level > GearRules.MaxLevel) return false;
            int maxCount = Capacity + GearRules.ExtraPerLevel * (gearLevels[GearRules.TripleIndex] +
                gearLevels[GearRules.AllSignsIndex] + gearLevels[GearRules.CrowdIndex]);
            if (!ValidItems(equipped, Slots) || !ValidItems(stock, StockSize)) return false;
            // 장터에서는 오늘 사용했던 연쇄 물품을 교체했을 수 있다.
            bool canChain = report == ReportStage.Market;
            foreach (int id in equipped)
                if (id is >= 25 and <= 30 or >= 34 and <= 37 or 41) canChain = true;
            if (!canChain && delivered > actionId * maxCount * (HasCork ? GearRules.DoubleFactor : 1)) return false;
            if (promotionPending && (report != ReportStage.Market || !IsPromotionDay(day + 1))) return false;
            if (IsChoosing)
            {
                if (!CanHaul || briefingPending || orderPending || !HasCork ||
                    bottle.Length > Capacity || uncorkRoll < 1 || uncorkRoll > GearRules.CorkOutcomes) return false;
                for (int i = 0; i < bottle.Length; i++)
                    if ((uint)bottle[i] >= BoardSize || Array.IndexOf(bottle, bottle[i]) != i) return false;
            }
            else if (uncorkRoll != 0) return false;
            if (orderPending && (day != 1 || actionId != 0 || report != ReportStage.River)) return false;
            if (merchantPending && (day != 1 || report != ReportStage.Settled)) return false;
            if (tutorialRun && day != 1) return false;
            if (briefingPending && (day < 2 || actionId != 0 || report != ReportStage.River)) return false;
            if (report == ReportStage.Market)
            {
                if (stock.Length != StockSize || Shortfall > 0 || day >= LastDay) return false;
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

        private bool ValidItems(int[] items, int limit)
        {
            if (items == null || items.Length > limit) return false;
            ulong seen = 0;
            foreach (int id in items)
            {
                if (id < 1 || id > (longRun ? ItemCount : 30) || (seen & (1UL << id)) != 0) return false;
                seen |= 1UL << id;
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
