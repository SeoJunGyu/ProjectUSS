using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class TitleVolumeSlider : Slider, ICancelHandler
    {
        [SerializeField] private Text percentage;
        [SerializeField] private GameObject focus;
        public int Level => Mathf.RoundToInt(value) * 5;
        public event Action Changed;
        public event Action Cancelled;

        public void ShowLevel(int level)
        {
            SetValueWithoutNotify(level / 5f);
            RefreshLabel();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            onValueChanged.AddListener(NotifyChange);
        }

        protected override void OnDisable()
        {
            onValueChanged.RemoveListener(NotifyChange);
            if (focus != null)
            {
                focus.SetActive(false);
            }

            base.OnDisable();
        }

        private void NotifyChange(float step)
        {
            RefreshLabel();
            Changed?.Invoke();
        }

        private void RefreshLabel()
        {
            percentage.text = Level + "%";
        }

        public override void OnSelect(BaseEventData data)
        {
            base.OnSelect(data);
            focus.SetActive(true);
        }

        public override void OnDeselect(BaseEventData data)
        {
            base.OnDeselect(data);
            focus.SetActive(false);
        }

        public void OnCancel(BaseEventData data)
        {
            data.Use();
            Cancelled?.Invoke();
        }
    }
}
