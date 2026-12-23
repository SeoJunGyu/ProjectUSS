namespace AfterRiver.Saves
{
    // Ferry.json의 g01~g05 순서가 기존 저장 파일의 gearLevels 인덱스다.
    public static class GearRules
    {
        public const int CapacityIndex = 0;
        public const int TripleIndex = 1;
        public const int AllSignsIndex = 2;
        public const int CrowdIndex = 3;
        public const int CorkIndex = 4;
        public const int Count = CorkIndex + 1;
        public const int MaxLevel = 2;

        public const int BaseCapacity = 4;
        public const int MaxDirect = BaseCapacity + MaxLevel;
        public const int ExtraPerLevel = 2;
        public const int CrowdThreshold = 8;
        public const int DoubleFactor = 2;
        private const int GatherGearCount = CrowdIndex - TripleIndex + 1;
        public const int MaxCollected = (MaxDirect + GatherGearCount * MaxLevel * ExtraPerLevel) * DoubleFactor;

        // 봉인할 때 1~4 중 하나를 저장하고 마지막 값이면 실패한다. 기존 병도 같은 규칙으로 연다.
        public const int CorkOutcomes = 4;
        public const int FailurePercent = 100 / CorkOutcomes;
        public const int SuccessPercent = 100 - FailurePercent;

        public static int Gather(int[] levels, int direct, bool triple, bool allSigns)
        {
            int total = direct;
            if (triple) total += levels[TripleIndex] * ExtraPerLevel;
            if (allSigns) total += levels[AllSignsIndex] * ExtraPerLevel;
            if (total >= CrowdThreshold) total += levels[CrowdIndex] * ExtraPerLevel;
            return total;
        }
    }
}
