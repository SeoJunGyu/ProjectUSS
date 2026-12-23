using System;
using AfterRiver.Saves;

namespace AfterRiver.Harvest
{
    public sealed partial class HaulRules
    {
        // 미리 계산할 분량만 제한한다. 마지막 보충 뒤에도 조건이 맞으면 같은 인양을 계속한다.
        public const int BatchSize = 8;
        // 미리보기와 확정에 같은 순서를 쓴다. 다음 드래그 전까지 연출이 각 차수의 판을 읽는다.
        private readonly ShiftProgress river = new ShiftProgress();
        private readonly int[,] picks = new int[BatchSize + 1, MaxCollected];
        private readonly int[,] arrivals = new int[BatchSize + 1, MaxCollected];
        private readonly int[] waveSizes = new int[BatchSize + 1];
        private readonly int[] triggered = new int[BatchSize + 1];
        private readonly int[] signs = new int[3];
        public int WaveSize(int wave) => waveSizes[wave];
        public int Pick(int wave, int i) => picks[wave, i];
        public int Replacement(int wave, int i) => arrivals[wave, i];
        public int Triggered(int wave) => triggered[wave];

        private void PlanChains(ShiftProgress state, int[] charms, ref Haul haul)
        {
            CopyRiver(state);
            // 마개 선택 전에도 봉인에 쓰일 추첨 한 번을 반영한다.
            if (!state.IsChoosing && state.HasCork) Next(river);
            waveSizes[0] = haul.initial;
            triggered[0] = 0;
            for (int i = 0; i < haul.initial; i++) picks[0, i] = hand[i];
            RefillAndCheck(state, charms, 0, ref haul);
            CollectChains(state, charms, ref haul);
        }

        private void CopyRiver(ShiftProgress state)
        {
            Array.Copy(state.souls, river.souls, river.souls.Length);
            river.day = state.day;
            river.randomState = state.randomState;
        }

        // 다음 구간은 직전 보충 결과에서 시작한다. 마개와 직접 인양은 다시 추첨하지 않는다.
        public ShiftProgress ContinueChain(ShiftProgress state, Haul previous, out Haul haul)
        {
            haul = previous;
            if (state == null || !previous.Continues || state.randomState != previous.nextSeed || state.actionId == 0 ||
                (state.report != ReportStage.River && state.Remaining != 0) ||
                state.report == ReportStage.Settled || state.report == ReportStage.Market ||
                state.IsChoosing || state.delivered < previous.collected || state.earnings < previous.Pay) return null;
            CopyRiver(state);
            haul.chainStart = previous.chains;
            CollectChains(state, state.equipped, ref haul);
            return ApplyHaul(state, haul, previous);
        }

        private void CollectChains(ShiftProgress state, int[] charms, ref Haul haul)
        {
            while (haul.Continues && haul.BatchChains < BatchSize)
            {
                int wave = haul.BatchChains + 1;
                ulong used = 1UL << haul.anchor;
                for (int i = 0; i < haul.nextCount; i++)
                {
                    int slot = FindNearest(haul.anchor, used);
                    picks[wave, i] = slot;
                    used |= 1UL << slot;
                }
                triggered[wave] = haul.nextItems;
                waveSizes[wave] = haul.nextCount;
                haul.lit |= haul.nextItems;
                haul.chains++;
                haul.collected += haul.nextCount;
                RefillAndCheck(state, charms, wave, ref haul);
            }
            haul.nextSeed = river.randomState;
        }

        private void RefillAndCheck(ShiftProgress state, int[] charms, int wave, ref Haul haul)
        {
            int size = waveSizes[wave];
            int mask = 0;
            bool pair = false;
            Lights lights = default;
            Array.Clear(signs, 0, signs.Length);
            for (int i = 0; i < size; i++)
            {
                int slot = picks[wave, i];
                int soul = river.souls[slot];
                pair |= (mask & (1 << soul)) != 0;
                mask |= 1 << soul;
                signs[soul % 3]++;
                if (state.HasLights) lights.Add(soul);
                if (wave > 0) haul.principal += data.spirits[soul].@base;
                arrivals[wave, i] = river.souls[slot] = Draw(river);
            }

            if (size == 0 || haul.Escaped) return;
            int extra = 0;
            int active = 0;
            for (int i = 0; i < charms.Length; i++)
            {
                int id = charms[i];
                if (id < 25 || id > data.charms.Length || Array.IndexOf(charms, id) != i) continue;
                var item = data.charms[id - 1];
                bool match = item.trigger switch
                {
                    "sign" => signs[item.target] >= 2,
                    "aura" => lights.Count(item.target) >= 2,
                    "prism" => lights.All,
                    "twins" => lights.Twins,
                    "pair" => pair,
                    "spirit" => (mask & (1 << item.target)) != 0,
                    _ => false
                };
                if (!match) continue;
                active |= 1 << i;
                extra += item.pull;
            }
            haul.nextCount = extra;
            haul.nextItems = active;
            haul.anchor = picks[wave, size - 1];
        }

        private static int FindNearest(int anchor, ulong used)
        {
            int best = -1;
            float minimum = float.MaxValue;
            for (int slot = 0; slot < ShiftProgress.BoardSize; slot++)
            {
                if ((used & (1UL << slot)) != 0) continue;
                float dx = X(slot) - X(anchor), dy = Y(slot) - Y(anchor);
                float distance = dx * dx + dy * dy;
                if (distance >= minimum) continue;
                best = slot;
                minimum = distance;
            }
            return best;
        }
    }
}
