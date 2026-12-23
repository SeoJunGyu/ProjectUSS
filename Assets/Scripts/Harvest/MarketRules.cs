using System;
using AfterRiver.Saves;

namespace AfterRiver.Harvest
{
    public sealed class MarketRules
    {
        public const int RefreshCost = 4;
        private static readonly int[] firstOffers = { 1, 2, 7 };
        private readonly FerryTable data;
        private readonly HaulRules hauls;

        public MarketRules(FerryTable table, HaulRules rules)
        {
            data = table;
            hauls = rules;
        }

        public ShiftProgress Enter(ShiftProgress settled)
        {
            if (settled.report != ReportStage.Settled || settled.day >= settled.LastDay) return null;
            var next = settled.Copy();
            next.report = ReportStage.Market;
            next.merchantPending = false;
            next.promotionPending = ShiftProgress.IsPromotionDay(next.day + 1);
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

        // 판매일은 장터를 연 날 기준이다. 장비가 필요한 물품은 실제 장비 상태도 확인한다.
        public static bool CanSell(int id, int day) => id switch
        {
            3 or 5 or 20 => day >= 3,
            21 => day >= 5,
            23 or 24 => false,
            25 or 28 => day >= 1,
            26 => day >= 2,
            27 or 29 or 30 or 31 or 32 or 33 => day >= 3,
            34 or 35 or 36 => day >= 4,
            37 or 38 => day >= 6,
            39 or 40 => day >= 7,
            41 or 42 => day >= 9,
            _ => id >= 1 && id <= 24
        };

        public static bool CanSell(int id, ShiftProgress state)
        {
            if (!state.longRun && id > 30) return false;
            if (id != 23 && id != 24) return CanSell(id, state.day);
            // 2일차 장터부터 다음 날에 세 무늬를 모두 담을 수 있다.
            int possible = GearRules.Gather(state.gearLevels, state.Capacity, true, state.day >= 2);
            if (state.HasCork) possible *= GearRules.DoubleFactor;
            return id == 23 ? possible >= state.Capacity + 2 : possible >= 10;
        }

        public ShiftProgress Upgrade(ShiftProgress before, int index)
        {
            if (before.report != ReportStage.Market || (uint)index >= data.gear.Length) return null;
            int level = before.gearLevels[index];
            if (level >= GearRules.MaxLevel) return null;
            int cost = data.gear[index].cost[level];
            if (before.wallet < cost) return null;
            var next = before.Copy();
            next.wallet -= cost;
            next.gearLevels[index]++;
            return next;
        }

        // 이전 버전에서 뽑은 진열은 잠긴 칸만 교체한다. 보유품과 잔액은 그대로 둔다.
        public void RestoreStock(ShiftProgress state)
        {
            if (state.report != ReportStage.Market) return;
            for (int i = 0; i < state.stock.Length; i++)
            {
                if (CanSell(state.stock[i], state)) continue;
                for (int id = 1; id <= data.charms.Length; id++)
                {
                    if (!CanSell(id, state) || Array.IndexOf(state.stock, id) >= 0 ||
                        Array.IndexOf(state.equipped, id) >= 0) continue;
                    state.stock[i] = id;
                    break;
                }
            }
        }

        private int[] DrawStock(ShiftProgress state, bool first)
        {
            var row = new int[ShiftProgress.StockSize];
            int filled = 0;
            if (first)
            {
                foreach (int id in firstOffers)
                    if (Array.IndexOf(state.equipped, id) < 0) row[filled++] = id;
            }
            // 남은 후보에서 하나씩 빼므로 재추첨 반복 없이 여섯 칸이 채워진다.
            var pool = new int[data.charms.Length];
            int count = 0;
            for (int id = 1; id <= data.charms.Length; id++)
            {
                if (!CanSell(id, state) || Array.IndexOf(state.equipped, id) >= 0 || Array.IndexOf(state.stock, id) >= 0 ||
                    Array.IndexOf(row, id) >= 0) continue;
                pool[count++] = id;
            }
            // 빛의 물품을 배운 날부터 새 계열 한 칸을 확보한다. 보유품과 직전 진열은 제외한다.
            if (state.longRun && state.day >= 3)
            {
                int candidates = 0;
                for (int i = 0; i < count; i++)
                {
                    if (pool[i] < 31) continue;
                    (pool[candidates], pool[i]) = (pool[i], pool[candidates]);
                    candidates++;
                }
                if (candidates > 0)
                {
                    int pick = HaulRules.Next(state) % candidates;
                    row[filled++] = pool[pick];
                    pool[pick] = pool[--count];
                }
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
            if (before.report != ReportStage.Market || !CanSell(id, before) || Array.IndexOf(before.stock, id) < 0 ||
                Array.IndexOf(before.equipped, id) >= 0) return null;
            int cost = data.charms[id - 1].cost;
            if (before.wallet < cost) return null;
            int n = before.equipped.Length;
            bool full = n == before.Slots;
            if (full ? replace < 0 || replace >= n : replace != -1) return null;
            var next = before.Copy();
            next.wallet -= cost;
            if (!full) Array.Resize(ref next.equipped, n + 1);
            next.equipped[full ? replace : n] = id;
            return next;
        }

        public ShiftProgress StartTomorrow(ShiftProgress market)
        {
            if (market.report != ReportStage.Market || market.day >= market.LastDay) return null;
            var next = hauls.StartDay(market.randomState, market.day + 1, market.longRun);
            next.runId = market.runId;
            next.briefingPending = true;
            next.repeatBottleChoice = market.repeatBottleChoice;
            next.lastBottleOpen = market.lastBottleOpen;
            next.wallet = market.wallet;
            next.equipped = (int[])market.equipped.Clone();
            next.previousDelivered = market.TotalDelivered;
            next.offered = market.offered + market.Offering;
            next.gearLevels = (int[])market.gearLevels.Clone();
            if (next.day != 2) return next;
            // 첫 구매의 차이를 확인할 수 있도록 두 무늬를 첫 줄에 나란히 배치한다.
            int[] pair = { 0, 3, 0, 3, 1, 4, 4, 1 };
            Array.Copy(pair, next.souls, pair.Length);
            return next;
        }
    }
}
