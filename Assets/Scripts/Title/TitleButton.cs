using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public enum TitleAction
    {
        // 삭제한 장부의 직렬화 번호 3은 비워 둔다.
        Skip, Depart, Continue, Settings = 4, Storage, Quit,
        Back, Accept, Motion = 11,
        DisplayTab, AudioTab, InputTab, Contrast, Transitions, RightClick, Numbers, EnterKey,
        ColorPicker, Standard, Protan, Deutan, Tritan, ReplayTutorial,
        ExportSave, ImportSave, OpenTransfer, RestoreBackup, RestoreTemp, ReloadSave, KeepMain, PreviousFile, NextFile,
        Load1, Load2, Load3, Details1, Details2, Details3, Delete1, Delete2, Delete3
    }

    public sealed class TitleButton : Button, ICancelHandler, IPointerMoveHandler
    {
        [SerializeField] private TitleAction action;
        [SerializeField] private GameObject highlight;
        [SerializeField] private Text label;

        public TitleAction Action => action;
        public event Action<TitleButton> Focused;
        public event Action<TitleAction?> HintChanged;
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

        internal TitleButton CreateSibling(TitleAction newAction, string message)
        {
            var button = Instantiate(this, transform.parent);
            button.name = newAction.ToString();
            button.action = newAction;
            button.SetLabel(message);
            button.gameObject.SetActive(false);
            return button;
        }

        internal void ApplySkin(BlueLanternSkin skin)
        {
            if (action == TitleAction.Skip || label == null) return;
            var image = GetComponent<Image>();
            if (highlight != null)
            {
                // 보이지 않는 기본 포커스 장식은 기존 키보드 선택 범위만 유지한다.
                foreach (var graphic in highlight.GetComponentsInChildren<Image>(true))
                    graphic.enabled = false;
            }
            skin.Bind(this, image);
            image.raycastTarget = true;
        }

        internal void BindRecord(TitleAction details, Image band)
        {
            action = details;
            targetGraphic = band;
            transition = Transition.None;
            // 기록 자체에 포커스를 표시하고 불러오기와 삭제는 별도로 선택한다.
            var mark = new GameObject("RecordFocus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            mark.transform.SetParent(transform, false);
            mark.raycastTarget = false;
            mark.color = new Color32(251, 202, 125, 255);
            mark.rectTransform.anchorMin = new Vector2(0, 0);
            mark.rectTransform.anchorMax = new Vector2(0, 1);
            mark.rectTransform.offsetMin = new Vector2(0, 4);
            mark.rectTransform.offsetMax = new Vector2(4, -4);
            highlight = mark.gameObject;
            highlight.SetActive(false);
        }

        public void SetLabel(string message)
        {
            label.text = message;
        }

        internal void SetCompactWidth(float width)
        {
            ((RectTransform)transform).sizeDelta = new Vector2(width, 48);
            label.fontSize = 18;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            if (highlight == null) return;
            var rect = (RectTransform)highlight.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal void SetAvailable(bool available)
        {
            interactable = available;
            ShowFocus(false);
            if (!available) label.color = new Color32(134, 151, 166, 255);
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
            if (!IsInteractable())
            {
                return;
            }

            // 포인터가 같은 버튼으로 돌아올 때는 선택 이벤트가 다시 발생하지 않는다.
            if (data.selectedObject == gameObject)
            {
                HintChanged?.Invoke(action);
            }
            else if (data.delta.sqrMagnitude > 0)
            {
                Select();
            }
        }

        public override void OnPointerExit(PointerEventData data)
        {
            base.OnPointerExit(data);
            if (data.selectedObject == gameObject)
            {
                HintChanged?.Invoke(null);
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
            HintChanged?.Invoke(action);
        }

        public override void OnDeselect(BaseEventData data)
        {
            base.OnDeselect(data);
            HintChanged?.Invoke(null);
            ShowFocus(false);
        }

        public void OnCancel(BaseEventData data)
        {
            data.Use();
            Cancelled?.Invoke();
        }

        private void ShowFocus(bool selected)
        {
            if (highlight == null || (action == TitleAction.Continue && !interactable))
            {
                return;
            }

            highlight.SetActive(selected);
            if (label == null) return;
            label.color = selected ? Color.white : new Color32(246, 239, 215, 255);
        }
    }
}
