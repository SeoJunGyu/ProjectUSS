using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public sealed class UiTint : MonoBehaviour
    {
        [SerializeField] private UiRole role;
        private Graphic target;

        private void Awake()
        {
            target = GetComponent<Graphic>();
        }

        private void OnEnable()
        {
            UiTheme.Changed += RefreshColor;
            RefreshColor();
        }

        private void OnDisable()
        {
            UiTheme.Changed -= RefreshColor;
        }

        public void SetRole(UiRole value)
        {
            role = value;
            if (isActiveAndEnabled)
            {
                RefreshColor();
            }
        }

        private void RefreshColor()
        {
            target.color = UiTheme.Get(role, target.color);
        }
    }
}
