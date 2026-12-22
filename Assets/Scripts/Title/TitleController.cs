using System.IO;
using AfterRiver.Saves;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class TitleController : MonoBehaviour
    {
        private enum ScreenState { Arrival, Menu, Departure, Voyage, Ledger, Settings, Storage, Quit }

        [Header("나루터")]
        [SerializeField] private HarborOpening opening;
        [SerializeField] private VoyageController voyage;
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
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private TitleContrast contrast;
        [SerializeField] private UiPalette palette;
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private Text slotLabel;
        [SerializeField] private TitleButton accept;
        [SerializeField] private TitleButton back;

        [Header("오디오")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioSource uiSound;
        [SerializeField] private AudioClip selectSound;
        [SerializeField] private AudioClip confirmSound;

        private TitleButton[] buttons;
        private TitleButton lastChoice, replayTutorial;
        private ScreenState state;
        private SaveService save;
        private GamePreferences applied;
        public GamePreferences Settings => applied;
        private TitleVolumeSlider[] sliders;
        private int lastInputFrame = -1;
        private double nextSoundTime;
        private bool changingFocus;
        private bool hasStarted;
        private ShiftController shift;
        private ResourceRequest[] firstShiftAssets;

        private void Awake()
        {
            replayTutorial = accept.CreateSibling(TitleAction.ReplayTutorial, "튜토리얼부터");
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
            firstShiftAssets = ShiftController.Preload();
            save = new SaveService(GetSaveDirectory());
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            var args = System.Environment.GetCommandLineArgs();
            checkPractice = !Application.isEditor && Debug.isDebugBuild &&
                System.Array.IndexOf(args, "-checkTitle") >= 0 && System.Array.IndexOf(args, "-checkVoyage") >= 0;
#endif
            save.LoadProfile();
            applied = save.Current.settings;
            ApplyPresentation(applied);
            RefreshTitle();
            lastChoice = CanReplayEnding ? resume : firstVoyage;
            state = ScreenState.Arrival;
            dialog.SetActive(false);
            menu.gameObject.SetActive(false);
            arrival.SetActive(true);
            Focus(skip);
        }

        private static string GetSaveDirectory()
        {
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            // 첫 출근 체험도 자동 검사처럼 실제 기록과 분리한다.
            string[] args = System.Environment.GetCommandLineArgs();
            bool isolated = System.Array.IndexOf(args, "-checkTitle") >= 0 ||
                System.Array.IndexOf(args, "-previewTutorial") >= 0;
            if (Debug.isDebugBuild && !Application.isEditor && isolated)
            {
                int index = System.Array.IndexOf(args, "-testProfile");
                if (index < 0 || index + 1 >= args.Length || !System.Guid.TryParse(args[index + 1], out var id))
                {
                    id = System.Guid.NewGuid();
                }

                return Path.Combine(Application.dataPath, "..", "Checks", "Profiles", id.ToString("N"));
            }
#endif
            return Application.persistentDataPath;
        }

        private bool HasRun => checkPractice ? save.Current.HasVoyage :
            save.Current.HasShift && !save.Current.shifts[0].IsExecuted && !save.Current.shifts[0].IsCleared;
        private bool CanReplayEnding => !checkPractice && save.Current.HasShift && save.Current.shifts[0].IsCleared;
        private bool CanReplayTutorial => !checkPractice && save.Current.firstHaulComplete;
        private bool checkPractice;

        private void RefreshTitle()
        {
            firstVoyage.SetLabel(save.Current.HasShift ? "새 출근 시작" : "첫 출근 시작");
            slotLabel.text = save.Current.HasShift && save.Current.shifts[0].IsCleared ? "수석 차사 · 완주" :
                save.Current.HasShift && save.Current.shifts[0].IsExecuted ? "참수 · 근무 종료" :
                save.Current.HasVoyage ? "연습 기록 보존" : "근무 기록 없음";
            foreach (var button in buttons)
                if (button.Action == TitleAction.Ledger) button.SetLabel("근무 장부");
            // 완주 기록을 불러올 때는 납부를 반복하지 않고 엔딩으로 바로 진입한다.
            resume.SetLabel(CanReplayEnding ? "엔딩 다시 보기" : "이어하기");
            resume.interactable = HasRun || CanReplayEnding;
            slotLabel.gameObject.SetActive(!resume.interactable);
            if (resume.interactable)
            {
                resume.GetComponentInChildren<Text>(true).color = new Color32(246, 239, 215, 255);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame)
            {
                Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            }

            if (dialog.activeSelf && fade.alpha < 1)
            {
                fade.alpha = Mathf.Min(1, fade.alpha + Time.unscaledDeltaTime * 8);
            }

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
            menu.alpha = applied.reduceMotion || !applied.transitions ? 1 : 0.05f;
            ReturnToTitle();
            if (save.IsReadOnly)
            {
                hint.text = save.Error;
            }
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
                    TitleAction.Depart => CanReplayTutorial ? "바로 시작하거나 튜토리얼부터 다시 배울 수 있습니다." :
                        "강림에게 첫 임무를 받고 영혼을 쓸어 담으세요.",
                    TitleAction.Continue when CanReplayEnding => "7일 완주 기록을 유지하며 마지막 명령과 정산 결과를 다시 봅니다.",
                    TitleAction.Continue => save.Current.HasShift && save.Current.shifts[0].report == ReportStage.Settled ?
                        "정산을 마쳤습니다. 납부 내역과 남은 명전을 확인합니다." : "마지막으로 저장한 지점부터 이어갑니다.",
                    TitleAction.Ledger => "지금까지 인계한 넋과 오늘 품삯을 확인하세요.",
                    TitleAction.Settings => "화면과 소리, 인양 조작을 설정하세요.",
                    TitleAction.Storage => "이 기기에 남아 있는 근무 기록을 확인하세요.",
                    TitleAction.Quit => "나루터를 떠나 게임을 종료합니다.",
                    _ => "진행 중인 근무가 없습니다."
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

            if (state == ScreenState.Voyage)
            {
                return;
            }

            if (state == ScreenState.Menu)
            {
                if (action == TitleAction.Continue || (action == TitleAction.Depart && !HasRun && !CanReplayTutorial))
                {
                    StartVoyage(action);
                    return;
                }

                OpenPanel(action);
                return;
            }

            if (state == ScreenState.Settings && settings.IsChoosingColor &&
                (action == TitleAction.Accept || action == TitleAction.Back))
            {
                settings.EndColorEdit(action == TitleAction.Accept);
                UiTheme.Apply(palette, settings.Draft.colorVision);
                heading.text = "환경설정";
                accept.SetLabel("적용");
                Focus(settings.ColorPicker);
                uiSound.PlayOneShot(selectSound, 0.22f);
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

            if (state == ScreenState.Departure)
            {
                if (action == TitleAction.Accept) StartVoyage(TitleAction.Depart);
                else if (action == TitleAction.ReplayTutorial && CanReplayTutorial) StartVoyage(action);
                return;
            }

            if (state == ScreenState.Quit && action == TitleAction.Accept)
            {
                QuitGame();
            }
        }

        private void StartVoyage(TitleAction action)
        {
            bool newRun = action != TitleAction.Continue;
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            // Phase 3 자동 검증 전용 프로필에서만 예전 연습을 연다.
            if (checkPractice)
            {
                if (newRun && !save.SaveVoyage(AfterRiver.Practice.PracticeRules.StartNewRun(1))) return;
                state = ScreenState.Voyage;
                dialog.SetActive(false);
                HideHarbor();
                EventSystem.current.SetSelectedGameObject(null);
                voyage.Open(save, uiSound, FinishVoyage);
                return;
            }
#endif
            if (!newRun && !save.Current.HasShift) return;

            state = ScreenState.Voyage;
            dialog.SetActive(false);
            menu.interactable = false;
            menu.blocksRaycasts = false;
            EventSystem.current.SetSelectedGameObject(null);
            uiSound.PlayOneShot(confirmSound, 0.28f);
            StartCoroutine(EnterRiver(action));
        }

        private System.Collections.IEnumerator EnterRiver(TitleAction action)
        {
            if (firstShiftAssets != null)
            {
                foreach (var request in firstShiftAssets)
                {
                    if (!request.isDone)
                    {
                        hint.text = "강가를 불러오는 중…";
                        yield return request;
                    }
                    if (request.asset != null) continue;
                    ReturnToTitle();
                    hint.text = "강가 자료를 불러오지 못했습니다. 다시 시도해 주세요.";
                    firstShiftAssets = ShiftController.Preload();
                    yield break;
                }
            }
            if (shift != null && !shift.MatchesTheme(save.Current.settings.highContrast))
            {
                Destroy(shift.gameObject);
                shift = null;
            }
            if (shift == null)
            {
                shift = ShiftController.Create(menu.transform.parent, hint.font, uiSound, opening);
            }
            if (action != TitleAction.Continue && !SaveNewShift(action))
            {
                ReturnToTitle();
                hint.text = save.Error;
                yield break;
            }
            shift.Open(save, FinishVoyage, HideHarbor);
            firstShiftAssets = null;
        }

        private bool SaveNewShift(TitleAction action)
        {
            var firstDay = shift.NewBoard(!save.Current.firstHaulComplete || action == TitleAction.ReplayTutorial);
            if (action == TitleAction.ReplayTutorial) return save.RestartTutorial(firstDay);
            return save.SaveShift(firstDay);
        }

        private void HideHarbor()
        {
            menu.gameObject.SetActive(false);
            opening.SetLogoVisible(false);
        }

        private void FinishVoyage()
        {
            lastInputFrame = Time.frameCount;
            opening.PlayScore(HarborOpening.Score.Harbor);
            opening.SetLogoVisible(true);
            RefreshTitle();
            lastChoice = resume.interactable ? resume : firstVoyage;
            ReturnToTitle();
        }

        private void OpenPanel(TitleAction action)
        {
            switch (action)
            {
                case TitleAction.Depart:
                    state = ScreenState.Departure;
                    heading.text = "새 출근 시작";
                    body.text = CanReplayTutorial ?
                        "새 출근을 시작하면 현재 근무 기록이 초기화됩니다.\n환경설정과 연습 기록은 유지됩니다.\n\n이야기는 두 경우 모두 이어집니다.\n튜토리얼부터 시작하면 첫 인양과 장터 이용법을 안내합니다." :
                        "지금의 근무 기록을 덮어쓰고 첫날부터 시작할까요?\n환경설정과 이전 연습 기록은 유지됩니다.";
                    break;
                case TitleAction.Ledger:
                    state = ScreenState.Ledger;
                    heading.text = "근무 장부";
                    body.text = DescribeShift();
                    break;
                case TitleAction.Settings:
                    state = ScreenState.Settings;
                    heading.text = "환경설정";
                    settings.BeginEdit(applied, accept);
                    break;
                case TitleAction.Storage:
                    state = ScreenState.Storage;
                    heading.text = "저장 파일 관리";
                    body.text = DescribeSave();
                    break;
                case TitleAction.Quit:
                    state = ScreenState.Quit;
                    heading.text = "게임 종료";
                    body.text = "오늘은 여기까지 할까요?\n게임을 닫고 바탕 화면으로 돌아갑니다.";
                    break;
                default:
                    return;
            }

            bool canAccept = state == ScreenState.Quit || state == ScreenState.Settings || state == ScreenState.Departure;
            menu.interactable = false;
            menu.blocksRaycasts = false;
            bool isSettings = state == ScreenState.Settings;
            fade.alpha = applied.transitions && !applied.reduceMotion ? 0.25f : 1;
            body.fontSize = isSettings ? 18 : 24;
            // 환경설정만 세로 공간을 늘리고 팝업 중심과 하단 여백은 그대로 유지한다.
            float extraHeight = isSettings ? 94 : 0;
            var panel = (RectTransform)body.transform.parent;
            panel.sizeDelta = new Vector2(800, 460 + extraHeight);
            panel.anchoredPosition = new Vector2(240, -130 + extraHeight * 0.5f);
            float textY = isSettings ? 395 : 181;
            body.rectTransform.anchoredPosition = new Vector2(30, -textY);
            records.SetActive(false);
            settings.gameObject.SetActive(isSettings);
            accept.gameObject.SetActive(canAccept);
            bool chooseTutorial = state == ScreenState.Departure && CanReplayTutorial;
            replayTutorial.gameObject.SetActive(chooseTutorial);
            accept.SetLabel(chooseTutorial ? "바로 시작" : state == ScreenState.Quit ? "종료" :
                state == ScreenState.Departure ? "새 출근" : "적용");
            back.SetLabel(canAccept ? "취소" : "돌아가기");
            // 확인은 왼쪽, 취소와 아니요는 오른쪽에 둔다. 단독 복귀 버튼만 중앙이다.
            float backX = chooseTutorial ? 520 : canAccept ? 404 : 304;
            float acceptX = chooseTutorial ? 88 : 204;
            if (chooseTutorial)
                ((RectTransform)replayTutorial.transform).anchoredPosition = new Vector2(304, -370);
            ((RectTransform)back.transform).anchoredPosition = new Vector2(backX, -370 - extraHeight);
            ((RectTransform)accept.transform).anchoredPosition = new Vector2(acceptX, -370 - extraHeight);
            dialog.SetActive(true);
            // 종료는 왼쪽에 두되 연속 입력으로 게임이 닫히지 않게 취소부터 선택한다.
            Focus(isSettings ? settings.SelectedTab : back);
            uiSound.PlayOneShot(confirmSound, 0.33f);
        }

        private string DescribeShift()
        {
            if (!save.Current.HasShift)
                return save.Current.HasVoyage ? "이전 연습 기록은 보존됩니다.\n새 출근을 선택해 첫 임무를 받으세요." : "첫 출근 후 인계 기록이 여기에 남습니다.";
            var shiftState = save.Current.shifts[0];
            if (shiftState.IsCleared)
                return $"수석 차사 · 7일 완주 · 납부 {shiftState.TotalPaid}닢 · 인계 {shiftState.TotalDelivered}명 · 보유 {shiftState.wallet}닢";
            if (shiftState.IsChoosing)
                return $"{shiftState.day}일차 · 마개 선택 대기 · 직접 담은 넋 {shiftState.bottle.Length}명 · 품삯 {shiftState.earnings}닢";
            if (shiftState.report == ReportStage.Market)
                return $"{shiftState.day}일차 장터 · 보유 {shiftState.wallet}닢 · 장착 {shiftState.equipped.Length}개";
            if (shiftState.IsExecuted)
                return $"{shiftState.day}일차 참수 · {shiftState.ExecutionReason} · {shiftState.Shortfall}닢 부족\n" +
                    $"누적 인계 {shiftState.TotalDelivered}명 · 납부 {shiftState.TotalPaid}닢 · 잔액 {shiftState.wallet}닢";
            if (shiftState.report == ReportStage.Settled)
                return $"{shiftState.day}일차 정산 완료 · 납부 {shiftState.Quota}닢 · 순수입 {shiftState.NetIncome}닢 · 보유 {shiftState.wallet}닢";
            if (shiftState.report == ReportStage.Review)
                return $"{shiftState.day}일차 보고 대기 · 품삯 {shiftState.earnings}닢 · 남은 인양 {shiftState.Remaining}회";
            return $"{shiftState.day}일차 · 인계 {shiftState.delivered}명 · 품삯 {shiftState.earnings}닢\n남은 인양 {ShiftProgress.DailyAttempts - shiftState.actionId}회";
        }

        private string DescribeSave()
        {
            if (save.IsReadOnly)
            {
                return save.Error + "\n기존 파일은 그대로 보존됩니다.";
            }

            if (save.Current.sequence == 0)
            {
                return "저장된 기록이 없습니다.\n\n환경설정에서 적용을 누르면 첫 기록이 만들어집니다.";
            }

            var saved = System.DateTime.Parse(save.Current.savedUtc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind).ToLocalTime();
            string voyage = DescribeShift();
            return $"최근 저장    {saved:yyyy.MM.dd   HH:mm:ss}\n\n환경설정 저장 완료   ·   {voyage}";
        }

        private void EditPreferences(TitleAction action)
        {
            if (action == TitleAction.Accept)
            {
                if (!save.ApplySettings(settings.Draft))
                {
                    ApplyPresentation(applied);
                    settings.BeginEdit(applied, accept);
                    body.text = save.Error;
                    Focus(settings.SelectedTab);
                    return;
                }

                applied = save.Current.settings;
                RefreshTitle();
                ReturnToTitle();
                hint.text = "환경설정을 저장했습니다.";
                uiSound.PlayOneShot(confirmSound, 0.33f);
                return;
            }

            if (action == TitleAction.ColorPicker)
            {
                settings.BeginColorEdit();
                heading.text = "색각 보정";
                accept.SetLabel("확인");
                Focus(settings.SelectedMode);
            }
            else
            {
                settings.SelectOption(action);
                if (settings.IsChoosingColor)
                {
                    UiTheme.Apply(palette, settings.Draft.colorVision);
                }
                else
                {
                    ApplyPresentation(settings.Draft);
                }
            }
            uiSound.PlayOneShot(selectSound, 0.23f);
        }

        private void PreviewVolume()
        {
            if (state != ScreenState.Settings)
            {
                return;
            }

            bool testEffect = settings.ReadVolume();
            ApplyPresentation(settings.Draft);

            // 드래그하는 동안에는 효과음을 겹쳐 재생하지 않는다.
            if (testEffect && Time.unscaledTimeAsDouble >= nextSoundTime)
            {
                nextSoundTime = Time.unscaledTimeAsDouble + 0.12;
                uiSound.PlayOneShot(selectSound, 0.23f);
            }
        }

        private void ApplyPresentation(GamePreferences values)
        {
            UiTheme.Apply(palette, values.colorVision);
            contrast.SetContrast(values.highContrast);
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
