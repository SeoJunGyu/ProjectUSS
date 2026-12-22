using System;
using AfterRiver.Saves;

namespace AfterRiver.Harvest
{
    public enum BottleChoice { Keep, Double, Escape }

    public sealed partial class HaulRules
    {
        public void Prepare(ShiftProgress state)
        {
            Limit = state.Capacity;
            Count = state.bottle.Length;
            if (Count > 0) Array.Copy(state.bottle, hand, Count);
        }

        public static int GatherCount(ShiftProgress state, int direct, bool triple, bool allSigns)
        {
            var gear = state.gearLevels;
            int total = direct;
            if (triple) total += gear[1] * 2;
            if (allSigns) total += gear[2] * 2;
            if (total >= 8) total += gear[3] * 2;
            return total;
        }

        // 마지막 직접 선택 칸에서 가까운 순서. 거리가 같으면 먼저 본 작은 자리 번호를 유지한다.
        private void AppendNearest(int target)
        {
            if (target <= Count) return;
            int anchor = hand[Count - 1];
            ulong used = 0;
            for (int i = 0; i < Count; i++) used |= 1UL << hand[i];
            for (int i = Count; i < target; i++)
            {
                int best = FindNearest(anchor, used);
                used |= 1UL << best;
                hand[i] = best;
            }
        }

        public ShiftProgress SealBottle(ShiftProgress state)
        {
            if (!state.CanHaul || state.IsChoosing || state.gearLevels[4] == 0 ||
                Count == 0 || Count > state.Capacity) return null;
            var next = state.Copy();
            next.bottle = new int[Count];
            Array.Copy(hand, next.bottle, Count);
            next.uncorkRoll = 1 + Next(next) % 4;
            return next;
        }

        public Haul Forecast(ShiftProgress state, BottleChoice choice)
        {
            return Calculate(state, state.equipped, 0, choice);
        }

        public Haul Choose(ShiftProgress state, bool open)
        {
            if (!state.IsChoosing) throw new InvalidOperationException("저장된 병이 없습니다.");
            Prepare(state);
            var choice = !open ? BottleChoice.Keep : state.uncorkRoll == 4 ? BottleChoice.Escape : BottleChoice.Double;
            return Forecast(state, choice);
        }
    }
}
