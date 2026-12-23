using AfterRiver.Saves;

namespace AfterRiver.Harvest
{
    // 왼쪽 위 무늬와 별개인 넋의 빛. 드래그는 직접 고른 순서, 연쇄는 직전 파동만 센다.
    public struct Lights
    {
        private static readonly int[] hues = { 0, 1, 2, 1, 2, 0, 2, 0, 1, 0, 1, 2 };
        private static readonly string[] names = { "청", "홍", "금" };
        private int blue, red, gold, length, first, second, pairs;
        public bool Twins { get; private set; }
        public bool Returns { get; private set; }
        public bool All => blue > 0 && red > 0 && gold > 0;
        public static int Hue(int soul) => hues[soul];
        public static string Name(int soul) => names[Hue(soul)];
        public int Count(int hue) => hue == 0 ? blue : hue == 1 ? red : gold;

        public void Add(int soul)
        {
            int hue = Hue(soul);
            int row = soul % 3 * 3;
            int bit = 1 << (row + hue);
            Twins |= (pairs & (7 << row) & ~bit) != 0;
            pairs |= bit;
            if (hue == 0) blue++;
            else if (hue == 1) red++;
            else gold++;
            if (length == 0) first = hue;
            if (length == 1) second = hue;
            if (length == 2) Returns = first == hue && second != first;
            length++;
        }
    }

    public static class Trial
    {
        public static int Loss(int day) => day < ShiftProgress.FirstTrialDay ? 0 : day <= 7 ? 20 : day <= 11 ? 30 : 40;

        public static string Name(int day) => day switch
        {
            5 => "푸른 물안개", 6 => "붉은 여울", 7 => "금빛 문지기", 8 => "엇갈린 혼불",
            9 => "무명의 강", 10 => "갈라진 달", 11 => "끊긴 인연", 12 => "길 잃은 별",
            13 => "쌍둥이 넋", 14 => "마지막 나루", _ => "시련 없음"
        };

        public static string Goal(int day) => day switch
        {
            5 => "청빛 하나", 6 => "홍빛 둘", 7 => "금빛 둘",
            8 => "청·홍·금 모두", 9 => "서로 다른 이름 넷",
            10 => "같은 무늬에 다른 빛 둘", 11 => "첫 세 빛을 청·홍·청처럼", 12 => "세 무늬와 세 빛 모두",
            13 => "같은 무늬 셋 연속과 청빛 둘", 14 => "세 빛 모두와 첫·끝 무늬 일치",
            _ => ""
        };

        internal static bool Passed(int day, Lights lights, int distinct, bool triple, bool allSigns, bool sameEnds) => day switch
        {
            5 => lights.Count(0) > 0,
            6 => lights.Count(1) >= 2,
            7 => lights.Count(2) >= 2,
            8 => lights.All,
            9 => distinct >= 4,
            10 => lights.Twins,
            11 => lights.Returns,
            12 => allSigns && lights.All,
            13 => triple && lights.Count(0) >= 2,
            14 => lights.All && sameEnds,
            _ => true
        };
    }

    public sealed partial class HaulRules
    {
        private Lights ReadLights(ShiftProgress state)
        {
            Lights lights = default;
            if (!state.HasLights) return lights;
            for (int i = 0; i < Count; i++) lights.Add(state.souls[hand[i]]);
            return lights;
        }

        private bool HasSpirit(ShiftProgress state, int id)
        {
            for (int i = 0; i < Count; i++)
                if (state.souls[hand[i]] == id) return true;
            return false;
        }
    }
}
