using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class TitleController : MonoBehaviour
    {
        private enum ScreenState { Arrival, Menu, Departure, Ledger, Settings, Storage, Quit }

        [Header("나루터")]
        [SerializeField] private HarborOpening opening;
        [SerializeField] private GameObject arrival;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private Text hint;
        [SerializeField] private TitleButton firstVoyage;
        [SerializeField] private TitleButton resume;
        [SerializeField] private TitleButton skip;

        [Header("팝업")]
        [SerializeField] private GameObject dialog;
        [SerializeField] private Text heading;
        [SerializeField] private Text body;
        [SerializeField] private GameObject records;
        [SerializeField] private GameObject settings;
        [SerializeField] private TitleVolumeSlider masterVolume;
        [SerializeField] private TitleVolumeSlider musicVolume;
        [SerializeField] private TitleVolumeSlider effectsVolume;
        [SerializeField] private TitleButton motion;
        [SerializeField] private TitleButton accept;
        [SerializeField] private TitleButton back;

        [Header("오디오")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioSource uiSound;
        [SerializeField] private AudioClip selectSound;
        [SerializeField] private AudioClip confirmSound;

        private TitleButton[] buttons;
        private TitleButton lastChoice;
        private ScreenState state;
        private struct Preferences
        {
            public int master;
            public int music;
            public int effects;
            public bool reduceMotion;
        }

        private Preferences applied = new Preferences { master = 80, music = 100, effects = 100 };
        private Preferences preview;
        private TitleVolumeSlider[] sliders;
        private int lastInputFrame = -1;
        private double nextSoundTime;
        private bool changingFocus;
        private bool hasStarted;

        private void Awake()
        {
            buttons = GetComponentsInChildren<TitleButton>(true);
            sliders = GetComponentsInChildren<TitleVolumeSlider>(true);
        }

        private void OnEnable()
        {
            foreach (TitleButton button in buttons)
            {
                button.Clicked += HandleAction;
                button.Focused += CheckFocus;
                button.Cancelled += HandleCancel;
            }

            foreach (TitleVolumeSlider slider in sliders)
            {
                slider.Changed += PreviewVolume;
                slider.Cancelled += HandleCancel;
            }

            if (hasStarted)
            {
                ReturnToTitle();
            }
        }

        private void OnDisable()
        {
            foreach (TitleButton button in buttons)
            {
                button.Clicked -= HandleAction;
                button.Focused -= CheckFocus;
                button.Cancelled -= HandleCancel;
            }

            foreach (TitleVolumeSlider slider in sliders)
            {
                slider.Changed -= PreviewVolume;
                slider.Cancelled -= HandleCancel;
            }

            if (state == ScreenState.Settings)
            {
                ApplyPresentation(applied);
            }
        }

        private void Start()
        {
            InitializeGame();
        }

        private void InitializeGame()
        {
            hasStarted = true;
            CheckSaveSlot();
            ApplyPresentation(applied);
            lastChoice = firstVoyage;
            state = ScreenState.Arrival;
            dialog.SetActive(false);
            menu.gameObject.SetActive(false);
            arrival.SetActive(true);
            Focus(skip);
        }

        private void CheckSaveSlot()
        {
            // Phase 2에서 검증을 마친 항해 기록이 있을 때만 활성화한다.
            resume.interactable = false;
        }

        private void Update()
        {
            if (state == ScreenState.Arrival && opening.HasArrived)
            {
                ShowTitle();
            }

            if (menu.gameObject.activeSelf && menu.alpha < 1)
            {
                menu.alpha = Mathf.Min(1, menu.alpha + Time.unscaledDeltaTime * 4);
            }
        }

        private void ShowTitle()
        {
            opening.SkipIntro();
            lastInputFrame = Time.frameCount;
            arrival.SetActive(false);
            menu.gameObject.SetActive(true);
            menu.alpha = applied.reduceMotion ? 1 : 0.05f;
            ReturnToTitle();
        }

        private void ReturnToTitle()
        {
            state = ScreenState.Menu;
            opening.SkipIntro();
            arrival.SetActive(false);
            dialog.SetActive(false);
            menu.gameObject.SetActive(true);
            menu.interactable = true;
            menu.blocksRaycasts = true;
            Focus(lastChoice);
        }

        private void Focus(Selectable button)
        {
            changingFocus = true;
            EventSystem.current.SetSelectedGameObject(button.gameObject);
            changingFocus = false;
        }

        private void CheckFocus(TitleButton button)
        {
            if (state == ScreenState.Menu)
            {
                lastChoice = button;
                hint.text = button.Action switch
                {
                    TitleAction.Depart => "사공을 만나 첫 항해를 준비하세요.",
                    TitleAction.Ledger => "강에서 건져 올린 기억을 확인하세요.",
                    TitleAction.Settings => "소리의 크기와 배경 움직임을 조절하세요.",
                    TitleAction.Storage => "이 기기에 남아 있는 항해 기록을 확인하세요.",
                    TitleAction.Quit => "나루터를 떠나 게임을 종료합니다.",
                    _ => "진행 중인 항해가 없습니다."
                };
            }

            if (changingFocus || Time.unscaledTimeAsDouble < nextSoundTime)
            {
                return;
            }

            nextSoundTime = Time.unscaledTimeAsDouble + 0.09;
            uiSound.PlayOneShot(selectSound, 0.17f);
        }

        private void HandleCancel()
        {
            if (state == ScreenState.Arrival)
            {
                HandleAction(TitleAction.Skip);
                return;
            }

            HandleAction(state == ScreenState.Menu ? TitleAction.Quit : TitleAction.Back);
        }

        private void HandleAction(TitleAction action)
        {
            if (lastInputFrame == Time.frameCount)
            {
                return;
            }

            lastInputFrame = Time.frameCount;
            if (state == ScreenState.Arrival)
            {
                ShowTitle();
                return;
            }

            if (state == ScreenState.Menu)
            {
                OpenPanel(action);
                return;
            }

            if (action == TitleAction.Back)
            {
                ApplyPresentation(applied);
                ReturnToTitle();
                uiSound.PlayOneShot(selectSound, 0.22f);
                return;
            }

            if (state == ScreenState.Settings)
            {
                EditPreferences(action);
                return;
            }

            if (state == ScreenState.Quit && action == TitleAction.Accept)
            {
                QuitGame();
            }
        }

        private void OpenPanel(TitleAction action)
        {
            switch (action)
            {
                case TitleAction.Depart:
                    state = ScreenState.Departure;
                    heading.text = "첫 항해";
                    body.text = "사공   “뱃삯이 없다고? 닷새만 저 자석으로\n강바닥을 훑어.”\n\n서막과 인양 연습은 개발 중입니다.";
                    break;
                case TitleAction.Ledger:
                    state = ScreenState.Ledger;
                    heading.text = "기억 장부";
                    body.text = "찾은 기억   0 / 3     ·     이름표를 회수하면 기억이 열립니다.";
                    break;
                case TitleAction.Settings:
                    state = ScreenState.Settings;
                    heading.text = "환경설정";
                    body.text = "이 설정은 게임을 종료할 때까지 유지됩니다.";
                    preview = applied;
                    masterVolume.ShowLevel(preview.master);
                    musicVolume.ShowLevel(preview.music);
                    effectsVolume.ShowLevel(preview.effects);
                    motion.SetLabel(preview.reduceMotion ? "켜짐" : "꺼짐");
                    break;
                case TitleAction.Storage:
                    state = ScreenState.Storage;
                    heading.text = "저장 파일 관리";
                    body.text = "저장된 항해가 없습니다.\n\n항해 저장과 불러오기는 개발 중입니다.";
                    break;
                case TitleAction.Quit:
                    state = ScreenState.Quit;
                    heading.text = "게임 종료";
                    body.text = "오늘은 여기까지 할까요?\n게임을 닫고 바탕 화면으로 돌아갑니다.";
                    break;
                default:
                    return;
            }

            bool canAccept = state == ScreenState.Quit || state == ScreenState.Settings;
            menu.interactable = false;
            menu.blocksRaycasts = false;
            bool isSettings = state == ScreenState.Settings;
            body.fontSize = isSettings ? 20 : 24;
            float textY = isSettings ? 84 : state == ScreenState.Ledger ? 108 : 181;
            body.rectTransform.anchoredPosition = new Vector2(30, -textY);
            records.SetActive(state == ScreenState.Ledger);
            settings.SetActive(state == ScreenState.Settings);
            accept.gameObject.SetActive(canAccept);
            accept.SetLabel(state == ScreenState.Quit ? "종료" : "적용");
            back.SetLabel(canAccept ? "취소" : "돌아가기");
            // 확인은 왼쪽, 취소와 아니요는 오른쪽에 둔다. 단독 복귀 버튼만 중앙이다.
            float backX = canAccept ? 404 : 304;
            ((RectTransform)back.transform).anchoredPosition = new Vector2(backX, -370);
            ((RectTransform)accept.transform).anchoredPosition = new Vector2(204, -370);
            dialog.SetActive(true);
            // 종료는 왼쪽에 두되 연속 입력으로 게임이 닫히지 않게 취소부터 선택한다.
            Focus(isSettings ? masterVolume : back);
            uiSound.PlayOneShot(confirmSound, 0.33f);
        }

        private void EditPreferences(TitleAction action)
        {
            if (action == TitleAction.Accept)
            {
                applied = preview;
                ReturnToTitle();
                uiSound.PlayOneShot(confirmSound, 0.33f);
                return;
            }

            if (action != TitleAction.Motion)
            {
                return;
            }

            preview.reduceMotion = !preview.reduceMotion;
            motion.SetLabel(preview.reduceMotion ? "켜짐" : "꺼짐");
            ApplyPresentation(preview);
            uiSound.PlayOneShot(selectSound, 0.23f);
        }

        private void PreviewVolume()
        {
            if (state != ScreenState.Settings)
            {
                return;
            }

            bool testEffect = preview.effects != effectsVolume.Level;
            preview.master = masterVolume.Level;
            preview.music = musicVolume.Level;
            preview.effects = effectsVolume.Level;
            ApplyPresentation(preview);

            // 드래그하는 동안에는 효과음을 겹쳐 재생하지 않는다.
            if (testEffect && Time.unscaledTimeAsDouble >= nextSoundTime)
            {
                nextSoundTime = Time.unscaledTimeAsDouble + 0.12;
                uiSound.PlayOneShot(selectSound, 0.23f);
            }
        }

        private void ApplyPresentation(Preferences values)
        {
            SetGroupVolume("MasterVolume", values.master);
            SetGroupVolume("BGMVolume", values.music);
            SetGroupVolume("SFXVolume", values.effects);

            // 믹서의 최저값(-80 dB)에서도 미세 신호가 남을 수 있어 0%는 완전 음소거한다.
            bool muteBackground = values.master == 0 || values.music == 0;
            bool muteEffects = values.master == 0 || values.effects == 0;
            uiSound.mute = muteEffects;
            opening.SetPresentation(muteBackground, muteEffects, values.reduceMotion);
        }

        private void SetGroupVolume(string parameter, int percent)
        {
            float decibels = percent <= 0 ? -80f : 20f * Mathf.Log10(percent / 100f);
            if (!mixer.SetFloat(parameter, decibels))
            {
                Debug.LogError($"오디오 믹서에서 {parameter} 파라미터를 찾을 수 없습니다.", this);
            }
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
