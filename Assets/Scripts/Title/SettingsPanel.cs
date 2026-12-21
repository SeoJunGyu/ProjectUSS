using AfterRiver.Saves;
using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private TitleButton[] tabs;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private GameObject[] markers;
        [SerializeField] private TitleVolumeSlider master;
        [SerializeField] private TitleVolumeSlider music;
        [SerializeField] private TitleVolumeSlider effects;
        [SerializeField] private TitleButton contrast;
        [SerializeField] private TitleButton transitions;
        [SerializeField] private TitleButton motion;
        [SerializeField] private TitleButton rightClick;
        [SerializeField] private TitleButton numbers;
        [SerializeField] private TitleButton enterKey;
        [SerializeField] private Text message;
        [SerializeField] private TitleButton colorPicker;
        [SerializeField] private GameObject colorPage;
        [SerializeField] private TitleButton[] colorModes;
        [SerializeField] private GameObject[] colorMarkers;
        [SerializeField] private Text previewTitle;

        private Selectable[][] controls;
        private TitleButton apply;
        private GamePreferences draft;
        private ColorVisionMode previousColor;
        public bool IsChoosingColor => colorPage.activeSelf;
        public TitleButton ColorPicker => colorPicker;
        public TitleButton SelectedMode => colorModes[(int)draft.colorVision];
        public GamePreferences Draft => draft;
        public TitleButton SelectedTab => tabs[draft.lastTab];

        private TitleButton[] hintButtons;

        private void OnEnable()
        {
            hintButtons ??= new[]
            {
                contrast, colorPicker, transitions, motion, rightClick, numbers, enterKey,
                colorModes[0], colorModes[1], colorModes[2], colorModes[3]
            };
            foreach (var button in hintButtons)
            {
                button.HintChanged += ShowHint;
            }
        }

        private void OnDisable()
        {
            foreach (var button in hintButtons)
            {
                button.HintChanged -= ShowHint;
            }
        }

        public void BeginEdit(GamePreferences applied, TitleButton applyButton)
        {
            // 패널은 비활성일 때도 처음 열 수 있으므로 최초 편집 시 한 번만 연결한다.
            if (controls == null)
            {
                foreach (var label in pages[2].GetComponentsInChildren<Text>(true))
                {
                    if (label.name == "RightClick label") label.text = "우클릭으로 취소";
                    if (label.name == "Numbers label") label.text = "숫자 키로 영혼 정보";
                    if (label.name == "EnterKey label") label.text = "Enter로 지시 확인";
                }
            }
            controls ??= new[]
            {
                new Selectable[] { contrast, colorPicker, transitions, motion },
                new Selectable[] { master, music, effects },
                new Selectable[] { rightClick, numbers, enterKey }
            };

            // 값 형식의 사본만 바꾼다. 적용을 눌러 저장하기 전까지 원래 값은 유지한다.
            apply = applyButton;
            draft = applied;
            master.ShowLevel(draft.master);
            music.ShowLevel(draft.music);
            effects.ShowLevel(draft.effects);
            RefreshSwitches();
            RefreshColorPreview();
            SelectTab(draft.lastTab);
        }

        private void SelectTab(int index)
        {
            colorPage.SetActive(false);
            draft.lastTab = index;
            for (int i = 0; i < pages.Length; i++)
            {
                tabs[i].gameObject.SetActive(true);
                pages[i].SetActive(i == index);
                markers[i].SetActive(i == index);
            }

            ConnectNavigation(index);
            ShowHint(null);
        }

        private void ShowHint(TitleAction? action)
        {
            message.text = action switch
            {
                TitleAction.Contrast => "메뉴 배경을 검게, 글자를 흰색으로 바꿔 읽기 쉽게 합니다.",
                TitleAction.Transitions => draft.reduceMotion
                    ? "움직임 줄이기가 켜져 있어 메뉴가 바로 나타납니다."
                    : "켜면 메뉴와 팝업이 서서히 나타나고, 끄면 바로 나타납니다.",
                TitleAction.Motion => "입항 연출을 건너뛰고 배경 움직임과 화면 전환 효과를 멈춥니다.",
                TitleAction.RightClick => "인양 중 우클릭으로 취소합니다. 꺼도 Esc로 취소할 수 있습니다.",
                TitleAction.Numbers => "1~3으로 무늬별 도감을 엽니다. 꺼도 [도감]을 누르면 됩니다.",
                TitleAction.EnterKey => "Enter로 대화를 넘깁니다. 꺼도 [다음]과 [일 시작]을 누르면 됩니다.",
                TitleAction.ColorPicker => "색각 보정을 열어 안전과 위험을 구분하기 쉬운 색을 고르세요.",
                TitleAction.Standard => "안전은 민트색, 위험은 산호색으로 표시합니다.",
                TitleAction.Protan => "안전은 파란색, 위험은 노란색으로 표시합니다.",
                TitleAction.Deutan => "안전은 하늘색, 위험은 주황색으로 표시합니다.",
                TitleAction.Tritan => "안전은 청록색, 위험은 분홍색으로 표시합니다.",
                _ => GetTabHint()
            };
        }

        private string GetTabHint()
        {
            if (IsChoosingColor)
            {
                return "확인 후 화면 탭에서 적용을 누르면 설정이 저장됩니다.";
            }

            return draft.lastTab switch
            {
                0 => "F11  전체 화면 전환     ·     적용하면 설정이 저장됩니다.",
                1 => "바람과 물소리는 효과 음량으로 조절합니다.   좌우 방향키로 5%씩 변경합니다.",
                _ => "인양 전용 단축키입니다. 버튼에 마우스를 올리면 설명이 나옵니다."
            };
        }

        private void ConnectNavigation(int index)
        {
            // 설정 제목과 실제 스위치가 멀어도 아래 방향키는 첫 조작으로 이동한다.
            var rows = controls[index];
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? tabs[i - 1] : null,
                    selectOnRight = i < tabs.Length - 1 ? tabs[i + 1] : null,
                    selectOnDown = rows[0]
                };
            }

            for (int i = 0; i < rows.Length; i++)
            {
                var navigation = rows[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = i == 0 ? tabs[index] : rows[i - 1];
                navigation.selectOnDown = i == rows.Length - 1 ? apply : rows[i + 1];
                rows[i].navigation = navigation;
            }
        }

        public void SelectOption(TitleAction action)
        {
            switch (action)
            {
                case TitleAction.DisplayTab: SelectTab(0); return;
                case TitleAction.AudioTab: SelectTab(1); return;
                case TitleAction.InputTab: SelectTab(2); return;
                case TitleAction.Standard: SelectColorMode(ColorVisionMode.Standard); return;
                case TitleAction.Protan: SelectColorMode(ColorVisionMode.Protan); return;
                case TitleAction.Deutan: SelectColorMode(ColorVisionMode.Deutan); return;
                case TitleAction.Tritan: SelectColorMode(ColorVisionMode.Tritan); return;
                case TitleAction.Contrast: draft.highContrast = !draft.highContrast; break;
                case TitleAction.Transitions: draft.transitions = !draft.transitions; break;
                case TitleAction.Motion: draft.reduceMotion = !draft.reduceMotion; break;
                case TitleAction.RightClick: draft.rightClickRecover = !draft.rightClickRecover; break;
                case TitleAction.Numbers: draft.numberKeys = !draft.numberKeys; break;
                case TitleAction.EnterKey: draft.enterConfirm = !draft.enterConfirm; break;
                default: return;
            }

            RefreshSwitches();
            ShowHint(action);
        }

        public void BeginColorEdit()
        {
            previousColor = draft.colorVision;
            pages[0].SetActive(false);
            markers[0].SetActive(false);
            foreach (var tab in tabs)
            {
                tab.gameObject.SetActive(false);
            }

            colorPage.SetActive(true);
            for (int i = 0; i < colorModes.Length; i++)
            {
                colorModes[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? colorModes[i - 1] : null,
                    selectOnRight = i + 1 < colorModes.Length ? colorModes[i + 1] : null,
                    selectOnDown = apply
                };
            }
        }

        public void EndColorEdit(bool confirmed)
        {
            // 미리보기 취소는 다른 탭과 화면 설정의 편집값을 건드리지 않는다.
            if (!confirmed)
            {
                draft.colorVision = previousColor;
            }

            RefreshColorPreview();
            SelectTab(0);
        }

        private void SelectColorMode(ColorVisionMode mode)
        {
            draft.colorVision = mode;
            RefreshColorPreview();
            ShowHint(SelectedMode.Action);
        }

        private void RefreshColorPreview()
        {
            for (int i = 0; i < colorMarkers.Length; i++)
            {
                colorMarkers[i].SetActive(i == (int)draft.colorVision);
            }

            colorPicker.SetLabel(draft.colorVision switch
            {
                ColorVisionMode.Protan => "적색약   >",
                ColorVisionMode.Deutan => "녹색약   >",
                ColorVisionMode.Tritan => "청황색약   >",
                _ => "기본   >"
            });
            previewTitle.text = draft.colorVision switch
            {
                ColorVisionMode.Protan => "미리보기   ·   적색약 보정",
                ColorVisionMode.Deutan => "미리보기   ·   녹색약 보정",
                ColorVisionMode.Tritan => "미리보기   ·   청황색약 보정",
                _ => "미리보기   ·   기본 색상"
            };
        }

        private void RefreshSwitches()
        {
            SetSwitch(contrast, draft.highContrast);
            SetSwitch(transitions, draft.transitions);
            SetSwitch(motion, draft.reduceMotion);
            SetSwitch(rightClick, draft.rightClickRecover);
            SetSwitch(numbers, draft.numberKeys);
            SetSwitch(enterKey, draft.enterConfirm);
        }

        private static void SetSwitch(TitleButton button, bool isOn)
        {
            button.SetLabel(isOn ? "켜짐" : "꺼짐");
        }

        public bool ReadVolume()
        {
            bool effectsChanged = draft.effects != effects.Level;
            draft.master = master.Level;
            draft.music = music.Level;
            draft.effects = effects.Level;
            return effectsChanged;
        }
    }
}
