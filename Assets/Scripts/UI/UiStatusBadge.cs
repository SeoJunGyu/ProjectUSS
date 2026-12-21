using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class UiStatusBadge : MonoBehaviour
    {
        [SerializeField] private UiRole role;
        [SerializeField] private Image icon;
        [SerializeField] private Text caption;
        [SerializeField] private Sprite safe;
        [SerializeField] private Sprite danger;
        [SerializeField] private Sprite selected;
        [SerializeField] private Sprite disabled;

        private void OnValidate()
        {
            // Accent는 밑줄이나 게이지 같은 일반 그래픽에만 사용한다.
            if (role == UiRole.Accent)
            {
                role = UiRole.Safe;
            }
        }

        private void OnEnable()
        {
            UiTheme.Changed += RefreshColor;
            SetStatus(role);
        }

        private void OnDisable()
        {
            UiTheme.Changed -= RefreshColor;
        }

        // 상태 자체가 바뀔 때만 모양과 문구를 교체한다.
        public void SetStatus(UiRole value)
        {
            (Sprite symbol, string label) = value switch
            {
                UiRole.Safe => (safe, "안전"),
                UiRole.Danger => (danger, "위험"),
                UiRole.Selected => (selected, "선택"),
                UiRole.Disabled => (disabled, "사용 불가"),
                _ => throw new System.ArgumentOutOfRangeException(nameof(value))
            };

            role = value;
            icon.sprite = symbol;
            caption.text = label;
            RefreshColor();
        }

        private void RefreshColor()
        {
            icon.color = UiTheme.Get(role, icon.color);
            caption.color = icon.color;
        }
    }
}
