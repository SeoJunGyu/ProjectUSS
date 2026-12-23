using System;
using AfterRiver.Saves;

namespace AfterRiver.Harvest
{
    [Serializable]
    public sealed class FerryTable
    {
        [Serializable]
        public class Spirit
        {
            public string id, name, rule, symbol, tale;
            public int @base, row, col, firstDay, weight;
        }

        [Serializable]
        public class Charm
        {
            public string id, name, condition;
            public int cost, percent, row, col, pull, target, loss;
            public string trigger;
            public string Effect => pull > 0 ? $"연쇄 +{pull}명" : $"품삯 +{percent}%";
        }

        [Serializable]
        public class Gear
        {
            public string id, name, description;
            public int[] cost;
        }

        public Gear[] gear;
        public int columns, cellPixels;
        public string rowOrigin;
        public Spirit[] spirits;
        public Charm[] charms;
        public int[] quotas;

        public void CheckTable()
        {
            if (spirits.Length != 12 || charms.Length != ShiftProgress.ItemCount || quotas.Length != ShiftProgress.Days || gear.Length != GearRules.Count ||
                columns != 12 || cellPixels != 24 || rowOrigin != "top")
                throw new FormatException("인양 데이터 개수 오류");
            for (int i = 0; i < quotas.Length; i++)
                if (quotas[i] != ShiftProgress.QuotaForDay(i + 1)) throw new FormatException("할당 불일치");
            for (int i = 0; i < charms.Length; i++)
            {
                var item = charms[i];
                bool invalid = i < 24 || item.trigger == "direct" ? item.percent <= 0 || item.percent > 38 || item.pull != 0 || item.loss < 0 || item.loss > 20 :
                    item.pull != 2 || item.percent != 0 || (item.trigger switch
                    {
                        "aura" or "sign" => (uint)item.target >= 3,
                        "spirit" => (uint)item.target >= spirits.Length,
                        "pair" or "twins" or "prism" => false,
                        _ => true
                    });
                if (item.cost <= 0 || invalid) throw new FormatException("물품 수치 오류 " + item.id);
            }
            for (int i = 0; i < gear.Length; i++)
            {
                if (gear[i].id != "g" + (i + 1).ToString("00") || gear[i].cost.Length != GearRules.MaxLevel)
                    throw new FormatException("장비 ID 또는 단계 오류");
            }

            for (int i = 0; i < spirits.Length + charms.Length; i++)
            {
                bool soul = i < 12;
                if (soul && (string.IsNullOrEmpty(spirits[i].tale) || spirits[i].firstDay < 1 || spirits[i].firstDay > 7 ||
                    spirits[i].weight <= 0 || spirits[i].@base < ShiftProgress.MinBasePay || spirits[i].@base > ShiftProgress.MaxBasePay))
                    throw new FormatException("영혼 배치 정보 오류");
                var id = soul ? spirits[i].id : charms[i - 12].id;
                int row = soul ? spirits[i].row : charms[i - 12].row;
                int col = soul ? spirits[i].col : charms[i - 12].col;
                if (id != (soul ? "s" : "i") + (soul ? i + 1 : i - 11).ToString("00") ||
                    row != i / 12 || col != i % 12)
                    throw new FormatException("인양 시트와 ID 불일치 " + id);
            }
        }
    }

    public struct Haul
    {
        public int principal, allowance, percent, lit;
        public int collected, gathered, initial, chains;
        internal int nextCount, nextItems, anchor, nextSeed, chainStart;
        public bool Continues => nextCount > 0;
        public int BatchChains => chains - chainStart;
        public int ChainNumber(int wave) => chainStart + wave;
        public bool IsContinuation => chainStart > 0;
        public bool Escaped => initial < gathered;
        public bool Doubled => initial > gathered;
        public int Subtotal => principal + allowance;
        public int trialLoss, itemLoss, missed;
        private const int MaxLossPercent = 75;
        public int Loss => Math.Min(MaxLossPercent, trialLoss + itemLoss);
        public int PayAt(int bonus) => (int)Math.Min(int.MaxValue, (long)Subtotal * (100 + bonus) / 100 * (100 - Loss) / 100);
        public int Pay => PayAt(percent);
    }

    public sealed partial class HaulRules
    {
        public const int HandLimit = GearRules.BaseCapacity;
        public event Action<ShiftProgress, Haul> Committed;
        private readonly FerryTable data;
        public const int MaxDirect = GearRules.MaxDirect;
        public const int MaxCollected = GearRules.MaxCollected;
        public int Limit { get; private set; } = HandLimit;
        private readonly int[] hand = new int[MaxCollected];
        private readonly int[] bonuses = new int[MaxDirect];
        public int GetAllowance(int position) => bonuses[position];
        private readonly float[] offsets = new float[ShiftProgress.BoardSize];
        private readonly int[] crossed = new int[ShiftProgress.BoardSize];
        public int Count { get; private set; }
        public int this[int index] => hand[index];

        public HaulRules(FerryTable table)
        {
            data = table;
            table.CheckTable();
        }

        // 장식용 난수의 영향을 받지 않도록 판의 다음 난수만 저장한다.
        internal static int Next(ShiftProgress state)
        {
            state.randomState = (int)(state.randomState * 48271L % 2147483647L);
            return state.randomState;
        }

        // 첫 줄은 왼쪽부터 쓸었을 때 수당의 이유를 바로 볼 수 있게 고정한다.
        private static readonly int[] lesson = { 0, 3, 0, 3, 0, 3, 0, 3, 3, 0, 0, 0 };

        private int Draw(ShiftProgress state)
        {
            int total = 0;
            foreach (var spirit in data.spirits)
                if (spirit.firstDay <= state.day) total += spirit.weight;

            if (total == 0) throw new FormatException("오늘 등장할 영혼이 없습니다.");
            int roll = Next(state) % total;
            for (int i = 0; i < data.spirits.Length; i++)
            {
                var spirit = data.spirits[i];
                if (spirit.firstDay > state.day) continue;
                roll -= spirit.weight;
                if (roll < 0) return i;
            }
            throw new FormatException("영혼 가중치 오류");
        }

        public ShiftProgress StartRun(int seed, bool tutorial)
        {
            var first = StartDay(seed);
            first.orderPending = true;
            first.tutorialRun = tutorial;
            return first;
        }

        public ShiftProgress StartDay(int seed, int day = 1, bool longRun = true)
        {
            if (day < 1 || day > (longRun ? data.quotas.Length : ShiftProgress.LegacyDays)) throw new ArgumentOutOfRangeException(nameof(day));
            var state = new ShiftProgress { longRun = longRun, day = day, randomState = Math.Max(1, seed % int.MaxValue) };
            state.runId = state.randomState;
            for (int i = 0; i < state.souls.Length; i++)
                state.souls[i] = day == 1 && i < lesson.Length ? lesson[i] : Draw(state);
            EnsureNewSpirits(state);
            return state;
        }

        private void EnsureNewSpirits(ShiftProgress state)
        {
            // 첫 배치에서 빠진 신입 넋만 보충한다. 추가 추첨 없이 이후 인양 난수 순서를 유지한다.
            int slot = state.souls.Length - 1;
            for (int id = 0; id < data.spirits.Length; id++)
            {
                if (data.spirits[id].firstDay != state.day || Array.IndexOf(state.souls, id) >= 0) continue;
                while (slot >= 0 && data.spirits[state.souls[slot]].firstDay == state.day) slot--;
                if (slot < 0) return;
                state.souls[slot--] = id;
            }
        }

        // 비교 전용 판은 이후 날짜의 영혼과 물품까지 미리 본다.
        public ShiftProgress StartComparison()
        {
            var state = StartDay(31415, 7, false);
            for (int i = 0; i < 12; i++) state.souls[i] = i % 4 * 3 + i / 4;
            return state;
        }

        public ShiftProgress RestoreBoard(ShiftProgress saved)
        {
            var state = saved.Copy();
            bool hasLocked = Array.Exists(state.souls, id => data.spirits[id].firstDay > state.day);
            if (!hasLocked) return state;
            for (int i = 0; i < state.souls.Length; i++)
            {
                if (state.actionId == 0 && state.day == 1 && i < lesson.Length)
                    state.souls[i] = lesson[i];
                else if (data.spirits[state.souls[i]].firstDay > state.day)
                    state.souls[i] = Draw(state);
            }
            return state;
        }

        public bool FollowsFirstRoute()
        {
            for (int i = 0; i < Count; i++)
            {
                if (hand[i] != i) return false;
            }
            return true;
        }

        public bool FinishedFirstRoute => Count == HandLimit && FollowsFirstRoute();

        public void Clear() => Count = 0;
        public bool Contains(int slot) => Array.IndexOf(hand, slot, 0, Count) >= 0;
        // 1280×720 기준. 클릭과 드래그는 같은 중심 좌표와 판정 반경을 사용한다.
        private const int OriginX = 164, OriginY = 152;
        private const int ColumnSpacing = 136, RowSpacing = 85;
        private const int HitRadius = 34;
        private const int HitRadiusSquared = HitRadius * HitRadius;

        public static float X(int slot) => OriginX + slot % ShiftProgress.BoardColumns * ColumnSpacing;
        public static float Y(int slot) => OriginY + slot / ShiftProgress.BoardColumns * RowSpacing;

        public static int Near(float x, float y)
        {
            int col = (int)Math.Round((x - OriginX) / ColumnSpacing);
            int row = (int)Math.Round((y - OriginY) / RowSpacing);
            int i = row * ShiftProgress.BoardColumns + col;
            if (row < 0 || row >= ShiftProgress.BoardRows || col < 0 || col >= ShiftProgress.BoardColumns) return -1;
            float dx = x - X(i), dy = y - Y(i);
            return dx * dx + dy * dy <= HitRadiusSquared ? i : -1;
        }

        // 한 프레임에 여러 넋을 지나도 진행 방향 순으로 담는다.
        public bool Sweep(float x, float y, float endX, float endY)
        {
            if (Count >= Limit) return false;
            float dx = endX - x, dy = endY - y;
            float length = dx * dx + dy * dy;
            int hits = 0;
            for (int i = 0; i < ShiftProgress.BoardSize; i++)
            {
                float a = X(i) - x, b = Y(i) - y;
                float t = length == 0 ? 0 : Math.Max(0, Math.Min(1, (a * dx + b * dy) / length));
                a -= dx * t;
                b -= dy * t;
                if (a * a + b * b > HitRadiusSquared || Contains(i)) continue;
                int index = hits++;
                while (index > 0 && offsets[index - 1] > t)
                {
                    offsets[index] = offsets[index - 1];
                    crossed[index] = crossed[index - 1];
                    index--;
                }
                offsets[index] = t;
                crossed[index] = i;
            }

            for (int i = 0; i < hits && Count < Limit; i++)
                hand[Count++] = crossed[i];
            return hits > 0;
        }

        public Haul Preview(ShiftProgress state, int[] charms, int extraDelivered = 0)
        {
            return Calculate(state, charms, extraDelivered, BottleChoice.Keep);
        }

        private Haul Calculate(ShiftProgress state, int[] charms, int extraDelivered, BottleChoice choice)
        {
            Haul result = default;
            if (Count == 0) return result;
            int moon = 0, jewel = 0, star = 0, kinds = 0, last = -1, streak = 0;
            bool triple = false, rare = false, alternating = true;
            int two = 0, four = 0;
            int first = state.souls[hand[0]] % 3;
            for (int i = 0; i < Count; i++)
            {
                int soul = state.souls[hand[i]];
                int sign = soul % 3;
                kinds |= 1 << soul;
                int value = data.spirits[soul].@base;
                rare |= value >= 6;
                if (value == 2) two++;
                if (value == 4) four++;
                if (last == sign) alternating = false;
                if (sign == 0) moon++;
                else if (sign == 1) jewel++;
                else star++;
                streak = last == sign ? streak + 1 : 1;
                triple |= streak >= 3;
                last = sign;
            }

            int gathered = GatherCount(state, Count, triple, moon * jewel * star > 0);
            int finalCount = choice switch
            {
                BottleChoice.Double => gathered * GearRules.DoubleFactor,
                BottleChoice.Escape => state.ProtectsHalf ? gathered / 2 : 0,
                _ => gathered
            };
            result.gathered = gathered;
            result.initial = result.collected = finalCount;
            AppendNearest(Math.Max(gathered, finalCount));
            for (int i = 0; i < finalCount; i++) result.principal += data.spirits[state.souls[hand[i]]].@base;
            PlanChains(state, charms, ref result);
            if (finalCount == 0) return result;

            for (int i = 0; i < Count; i++)
            {
                bonuses[i] = state.souls[hand[i]] switch
                {
                    0 when i == 0 => 1,
                    1 when i == Count - 1 => 1,
                    2 when i == 1 => 1,
                    3 when moon >= 2 => 1,
                    4 when jewel >= 2 => 1,
                    5 when star >= 2 => 1,
                    6 when triple => 2,
                    7 when moon * jewel * star > 0 => 2,
                    8 when Count == state.Capacity => 2,
                    _ => 0
                };
                if (i < finalCount) result.allowance += bonuses[i];
            }

            int distinct = 0;
            for (; kinds != 0; kinds &= kinds - 1) distinct++;
            // 인원 조건(22~24)은 첫 구간 내에 확정된다. 이후 연쇄는 같은 가산율과 감액률을 쓴다.
            int total = result.collected + extraDelivered;
            var lights = ReadLights(state);
            if (state.HasTrial && !Trial.Passed(state.day, lights, distinct, triple, moon * jewel * star > 0, first == last))
                result.trialLoss = Trial.Loss(state.day);
            ulong seen = 0;
            for (int i = 0; i < charms.Length; i++)
            {
                int id = charms[i];
                if (id < 1 || id > data.charms.Length || (seen & (1UL << id)) != 0) continue;
                seen |= 1UL << id;
                bool active = id switch
                {
                    1 => moon >= 2,
                    2 => jewel >= 2,
                    3 => star >= 2,
                    4 => Count > 1 && first == last,
                    5 => moon * jewel * star > 0,
                    6 => triple,
                    7 => Count == state.Capacity,
                    8 => distinct >= 4,
                    9 => Count == 3,
                    10 => Count >= 3 && alternating,
                    11 => Count > 1 && first == state.souls[hand[1]] % 3,
                    12 => distinct < Count,
                    >= 13 and <= 18 => CheckDay(id, state),
                    19 => two >= 2,
                    20 => four >= 2,
                    21 => rare,
                    22 => !result.Escaped && total == Count && total >= 4,
                    23 => total >= Count + 2,
                    24 => total >= 10,
                    >= 31 and <= 33 => lights.Count(id - 31) >= 2,
                    38 => lights.Returns,
                    39 => Count >= 4 && lights.Count(2) == 0,
                    40 => HasSpirit(state, 5),
                    42 => distinct >= 5,
                    _ => false
                };
                if (!active)
                {
                    int loss = data.charms[id - 1].loss;
                    if (loss > 0)
                    {
                        result.missed |= 1 << i;
                        result.itemLoss += loss;
                    }
                    continue;
                }
                result.lit |= 1 << i;
                result.percent += data.charms[id - 1].percent;
            }
            return result;
        }

        // 수당과 이번 인양을 더하기 전 상태로 검사한다.
        public static bool IsSundialTurn(int completed) => completed == 1 || completed == 3;

        private static bool CheckDay(int id, ShiftProgress before) => id switch
        {
            13 => before.actionId == 0,
            14 => before.actionId == ShiftProgress.DailyAttempts - 1,
            15 => IsSundialTurn(before.actionId),
            16 => before.earnings * 2L < before.Quota,
            17 => before.Shortfall == 0,
            18 => before.Shortfall > 0 && before.Shortfall <= 20,
            _ => false
        };

        // 드래그 한 번을 하나의 명령으로 처리한다. 저장이 실패하면 이전 판을 유지한다.
        public bool TryCommit(ShiftProgress before, Haul haul, SaveService save)
        {
            if (save != null)
            {
                if (!save.Current.firstHaulComplete && before.actionId == 0 && !FinishedFirstRoute) return false;
                if (save.Current.HasShift)
                {
                    var saved = save.Current.shifts[0];
                    if (!saved.CanHaul || saved.runId != before.runId || saved.actionId != before.actionId || saved.day != before.day) return false;
                }
            }

            var next = Resolve(before, haul);
            if (next == null || (save != null && !save.SaveShift(next))) return false;
            Committed?.Invoke(next, haul);
            return true;
        }

        public ShiftProgress Resolve(ShiftProgress before, Haul haul)
        {
            if (Count == 0 || !before.CanHaul || haul.IsContinuation) return null;
            // 병 선택 화면의 다른 예측이 버퍼를 덮었어도 확정한 차수를 다시 만든다.
            var replay = new Haul { gathered = haul.gathered, initial = haul.initial, collected = haul.initial };
            AppendNearest(Math.Max(haul.gathered, haul.initial));
            PlanChains(before, before.equipped, ref replay);
            if (replay.collected != haul.collected || replay.chains != haul.chains) return null;
            return ApplyHaul(before, haul, default);
        }

        private ShiftProgress ApplyHaul(ShiftProgress before, Haul haul, Haul previous)
        {
            // 전체 금액을 다시 계산해 차액만 반영한다. 구간별로 반올림하지 않는다.
            long earnings = (long)before.earnings + haul.Pay - previous.Pay;
            long delivered = (long)before.delivered + haul.collected - previous.collected;
            if (earnings > int.MaxValue || delivered + before.previousDelivered > int.MaxValue ||
                haul.principal < 0 || haul.collected < 0) return null;
            var next = before.Copy();
            next.earnings = (int)earnings;
            next.delivered = (int)delivered;
            if (!haul.IsContinuation)
            {
                next.bottle = Array.Empty<int>();
                next.uncorkRoll = 0;
                if (before.IsChoosing) next.lastBottleOpen = haul.Doubled || haul.Escaped;
                next.actionId++;
            }
            if (next.Remaining == 0)
                next.report = next.Shortfall == 0 ? ReportStage.Review : ReportStage.Executed;
            Array.Copy(river.souls, next.souls, river.souls.Length);
            next.randomState = river.randomState;
            return next;
        }
    }
}
