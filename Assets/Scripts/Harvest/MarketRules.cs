using System;
using AfterRiver.Saves;

namespace AfterRiver.Harvest
{
    public sealed class MarketRules
    {
        public const int RefreshCost = 4;
        private readonly FerryTable data;
        private readonly HaulRules hauls;

        public MarketRules(FerryTable table, HaulRules rules)
        {
            data = table;
            hauls = rules;
        }

        public ShiftProgress Enter(ShiftProgress settled)
        {
            if (settled.report != ReportStage.Settled || settled.day >= 7) return null;
            var next = settled.Copy();
            next.report = ReportStage.Market;
            next.merchantPending = false;
            next.stock = DrawStock(next, settled.day == 1);
            return next;
        }

        public ShiftProgress Refresh(ShiftProgress before)
        {
            if (before.report != ReportStage.Market || before.restocked || before.wallet < RefreshCost) return null;
            var next = before.Copy();
            next.wallet -= RefreshCost;
            next.restocked = true;
            next.stock = DrawStock(next, false);
            return next;
        }

        // 판매일은 장터를 연 날 기준이다. 추가 회수 장비가 아직 없는 동안 관련 물품은 제외한다.
        public static bool CanSell(int id, int day) => id switch
        {
            3 or 5 or 20 => day >= 3,
            21 => day >= 5,
            23 or 24 => false,
            _ => id >= 1 && id <= 24
        };

        // 이전 버전에서 뽑은 진열은 잠긴 칸만 교체한다. 보유품과 잔액은 그대로 둔다.
        public void RestoreStock(ShiftProgress state)
        {
            if (state.report != ReportStage.Market) return;
            for (int i = 0; i < state.stock.Length; i++)
            {
                if (CanSell(state.stock[i], state.day)) continue;
                for (int id = 1; id <= data.charms.Length; id++)
                {
                    if (!CanSell(id, state.day) || Array.IndexOf(state.stock, id) >= 0 ||
                        Array.IndexOf(state.equipped, id) >= 0) continue;
                    state.stock[i] = id;
                    break;
                }
            }
        }

        private int[] DrawStock(ShiftProgress state, bool first)
        {
            var row = new int[6];
            int filled = 0;
            if (first)
            {
                foreach (int id in new[] { 1, 2, 7 })
                    if (Array.IndexOf(state.equipped, id) < 0) row[filled++] = id;
            }
            // 남은 후보에서 하나씩 빼므로 재추첨 반복 없이 여섯 칸이 채워진다.
            var pool = new int[data.charms.Length];
            int count = 0;
            for (int id = 1; id <= data.charms.Length; id++)
            {
                if (!CanSell(id, state.day) || Array.IndexOf(state.equipped, id) >= 0 || Array.IndexOf(state.stock, id) >= 0 ||
                    Array.IndexOf(row, id) >= 0) continue;
                pool[count++] = id;
            }
            while (filled < row.Length)
            {
                int i = HaulRules.Next(state) % count;
                row[filled++] = pool[i];
                pool[i] = pool[--count];
            }
            return row;
        }

        public ShiftProgress Purchase(ShiftProgress before, int id, int replace = -1)
        {
            if (before.report != ReportStage.Market || !CanSell(id, before.day) || Array.IndexOf(before.stock, id) < 0 ||
                Array.IndexOf(before.equipped, id) >= 0) return null;
            int cost = data.charms[id - 1].cost;
            if (before.wallet < cost) return null;
            int n = before.equipped.Length;
            bool full = n == ShiftProgress.SlotsForDay(before.day);
            if (full ? replace < 0 || replace >= n : replace != -1) return null;
            var next = before.Copy();
            next.wallet -= cost;
            if (!full) Array.Resize(ref next.equipped, n + 1);
            next.equipped[full ? replace : n] = id;
            return next;
        }

        public ShiftProgress StartTomorrow(ShiftProgress market)
        {
            if (market.report != ReportStage.Market || market.day != 1) return null;
            var next = hauls.StartDay(market.randomState, market.day + 1);
            next.briefingPending = true;
            next.wallet = market.wallet;
            next.equipped = (int[])market.equipped.Clone();
            // 첫 구매의 차이를 확인할 수 있도록 두 무늬를 첫 줄에 나란히 배치한다.
            int[] pair = { 0, 3, 0, 3, 1, 4, 4, 1 };
            Array.Copy(pair, next.souls, pair.Length);
            return next;
        }
    }
}
