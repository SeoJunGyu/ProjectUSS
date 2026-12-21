using System;

namespace AfterRiver.Saves
{
    [Serializable]
    public sealed class ShiftProgress
    {
        public int actionId;
        public int day = 1;
        public int earnings;
        public int delivered;
        public int randomState;
        public int[] souls = new int[40];

        public const int DailyAttempts = 5;
        public const int FirstQuota = 36;
        public bool IsExecuted => day == 1 && actionId == DailyAttempts && earnings < FirstQuota;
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
