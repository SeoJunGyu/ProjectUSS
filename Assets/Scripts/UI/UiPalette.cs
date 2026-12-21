using System;
using AfterRiver.Saves;
using UnityEngine;

namespace AfterRiver.Presentation
{
    public enum UiRole { Safe, Danger, Selected, Disabled, Accent }

    [CreateAssetMenu(menuName = "After River/UI Palette")]
    public sealed class UiPalette : ScriptableObject
    {
        [Serializable]
        private struct Colors
        {
            public Color32 safe;
            public Color32 danger;
            public Color32 selected;
            public Color32 disabled;
            public Color32 accent;

            public Color Get(UiRole role) => role switch
            {
                UiRole.Safe => safe,
                UiRole.Danger => danger,
                UiRole.Selected => selected,
                UiRole.Disabled => disabled,
                UiRole.Accent => accent,
                _ => throw new ArgumentOutOfRangeException(nameof(role))
            };
        }

        [SerializeField] private Colors standard;
        [SerializeField] private Colors protan;
        [SerializeField] private Colors deutan;
        [SerializeField] private Colors tritan;

        public Color Get(ColorVisionMode mode, UiRole role) => mode switch
        {
            ColorVisionMode.Protan => protan.Get(role),
            ColorVisionMode.Deutan => deutan.Get(role),
            ColorVisionMode.Tritan => tritan.Get(role),
            _ => standard.Get(role)
        };
    }

    // 시작 씬에서 팔레트를 한 번 연결하고, 이후 씬과 풀에서 활성화되는 UI도 같은 값을 사용한다.
    public static class UiTheme
    {
        private static UiPalette palette;
        public static ColorVisionMode Mode { get; private set; }
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            palette = null;
            Mode = ColorVisionMode.Standard;
            Changed = null;
        }

        public static void Apply(UiPalette colors, ColorVisionMode mode)
        {
            if (palette == colors && Mode == mode)
            {
                return;
            }

            palette = colors;
            Mode = mode;
            Changed?.Invoke();
        }

        public static Color Get(UiRole role, Color fallback) =>
            palette == null ? fallback : palette.Get(Mode, role);
    }
}
