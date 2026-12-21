using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public enum TitleAction
    {
        Skip, Depart, Continue, Ledger, Settings, Storage, Quit,
        Back, Accept, Motion = 11
    }

    public sealed class TitleButton : Button, ICancelHandler, IPointerMoveHandler
    {
        [SerializeField] private TitleAction action;
        [SerializeField] private GameObject highlight;
        [SerializeField] private Text label;

        public TitleAction Action => action;
        public event Action<TitleButton> Focused;
        public event Action<TitleAction> Clicked;
        public event Action Cancelled;

        protected override void OnEnable()
        {
            base.OnEnable();
            onClick.AddListener(NotifyClick);
        }

        protected override void OnDisable()
        {
            onClick.RemoveListener(NotifyClick);
            ShowFocus(false);
            base.OnDisable();
        }

        public void SetLabel(string message)
        {
            label.text = message;
        }

        private void NotifyClick()
        {
            if (IsActive() && IsInteractable())
            {
                Clicked?.Invoke(action);
            }
        }

        public override void OnPointerEnter(PointerEventData data)
        {
            base.OnPointerEnter(data);
            if (IsInteractable() && data.delta.sqrMagnitude > 0)
            {
                Select();
            }
        }

        public void OnPointerMove(PointerEventData data)
        {
            if (IsInteractable() && data.delta.sqrMagnitude > 0 &&
                EventSystem.current.currentSelectedGameObject != gameObject)
            {
                Select();
            }
        }

        public override void OnSelect(BaseEventData data)
        {
            base.OnSelect(data);
            ShowFocus(true);
            Focused?.Invoke(this);
        }

        public override void OnDeselect(BaseEventData data)
        {
            base.OnDeselect(data);
            ShowFocus(false);
        }

        public void OnCancel(BaseEventData data)
        {
            data.Use();
            Cancelled?.Invoke();
        }

        private void ShowFocus(bool selected)
        {
            if (highlight == null || action == TitleAction.Continue)
            {
                return;
            }

            highlight.SetActive(selected);
            label.color = selected ? new Color32(34, 22, 36, 255) : new Color32(246, 239, 215, 255);
        }
    }
}
