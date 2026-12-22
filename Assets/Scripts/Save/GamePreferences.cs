using System;

namespace AfterRiver.Saves
{
    // 저장한 번호는 화면의 표시 순서가 달라져도 유지한다.
    public enum ColorVisionMode { Standard = 0, Protan = 1, Deutan = 2, Tritan = 3 }

    [Serializable]
    public struct GamePreferences
    {
        public int master;
        public int music;
        public int effects;
        public bool highContrast;
        public bool transitions;
        public bool reduceMotion;
        public bool rightClickRecover;
        public bool numberKeys;
        public bool enterConfirm;
        public int lastTab;
        public ColorVisionMode colorVision;

        public static GamePreferences Default => new GamePreferences
        {
            master = 80,
            music = 100,
            effects = 100,
            transitions = true,
            rightClickRecover = true,
            numberKeys = true,
            enterConfirm = true
        };

        public bool IsValid => IsVolume(master) && IsVolume(music) && IsVolume(effects)
            && lastTab >= 0 && lastTab < 3
            && colorVision >= ColorVisionMode.Standard && colorVision <= ColorVisionMode.Tritan;

        private static bool IsVolume(int value) => value >= 0 && value <= 100 && value % 5 == 0;
    }

    [Serializable]
    public struct VoyageRecord
    {
        public int clears;
        public int memoryMask;
    }

    [Serializable]
    public struct VoyageProgress
    {
        public int voyageId;
        public int actionId;
        public int step;
        public int night;
        public int selectedColumn;
        public int mass;
        public int basePrice;
        public int bonusHalfSteps;
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public const int CurrentVersion = 13;
        public int version = CurrentVersion;
        public long sequence;
        public string savedUtc;
        public GamePreferences settings = GamePreferences.Default;
        public VoyageRecord record;

        // JsonUtility의 참조형 null 처리에 의존하지 않는다. 진행 중인 항해는 최대 한 건이다.
        public VoyageProgress[] progress = Array.Empty<VoyageProgress>();
        public ShiftProgress[] shifts = Array.Empty<ShiftProgress>();
        // 재출근으로 초기화되는 근무 상태와 별개로, 첫 인양 완료 여부를 유지한다.
        public bool firstHaulComplete;
        public bool HasShift => shifts != null && shifts.Length == 1;
        public bool HasVoyage => progress != null && progress.Length == 1;
    }
}
