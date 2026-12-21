using System;
using AfterRiver.Saves;
using AfterRiver.Practice;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class VoyageController : MonoBehaviour
    {
        [Header("고정 테이블")]
        [SerializeField] private TextAsset boards, items, rulesTable, prologue, nights;
        [Header("공통 조작")]
        [SerializeField] private Button title, help, closeHelp, advance, skipStory, nextNight, replay;
        [SerializeField] private GameObject storyPage, boardPage, resultPage, helpPage;
        [SerializeField] private Text chapter, helpBody, notice;
        [SerializeField] private Image[] surfaces;
        [SerializeField] private AudioClip confirm, warning, select, bank, lowerSound, coin, hairpin, bell;

        private SaveService save;
        private PracticeRules rules;
        private AudioSource sound;
        private Action returnToTitle;
        private InputActionMap shortcuts;
        private int lastFrame;
        private GamePreferences Settings => save.Current.settings;
        private VoyageProgress State => save.Current.progress[0];
        private VoyageStep Step => (VoyageStep)State.step;
        private bool InPractice => PracticeRules.IsPractice(State);

        public void Open(SaveService service, AudioSource source, Action onReturn)
        {
            save = service;
            sound = source;
            returnToTitle = onReturn;
            lastFrame = Time.frameCount;
            gameObject.SetActive(true);
            helpPage.SetActive(false);
            notice.text = "";
            foreach (var surface in surfaces)
            {
                surface.color = Settings.highContrast ? Color.black : new Color32(10, 21, 41, 246);
            }
            ShowStep();
        }

        private void Awake()
        {
            rules = new PracticeRules(boards.text, items.text, rulesTable.text, prologue.text, nights.text);
            title.onClick.AddListener(Exit);
            help.onClick.AddListener(ToggleHelp);
            closeHelp.onClick.AddListener(ToggleHelp);
            advance.onClick.AddListener(() => Dispatch(VoyageCommand.Next));
            skipStory.onClick.AddListener(() => Dispatch(VoyageCommand.Skip));
            nextNight.onClick.AddListener(ContinueFromSummary);
            replay.onClick.AddListener(() => Dispatch(VoyageCommand.Replay));
            lower.onClick.AddListener(() => Dispatch(VoyageCommand.Lower));
            recover.onClick.AddListener(() => Dispatch(VoyageCommand.Recover));
            for (int i = 0; i < cells.Length; i++)
            {
                var command = (VoyageCommand)((int)VoyageCommand.Left + i);
                cells[i].onClick.AddListener(() => Dispatch(command));
            }

            // 메뉴의 Submit과 별도로, 활성화된 항해 화면만 단축키를 받는다.
            shortcuts = new InputActionMap("Voyage");
            Bind("Help", "<Keyboard>/f1", ToggleHelp);
            Bind("Back", "<Keyboard>/escape", Exit);
            Bind("Enter", "<Keyboard>/enter", Submit).AddBinding("<Keyboard>/numpadEnter");
            Bind("Skip", "<Keyboard>/space", () =>
            {
                if (Step <= VoyageStep.Warning)
                {
                    Dispatch(VoyageCommand.Skip);
                }
            });
            Bind("Left", "<Keyboard>/1", () => Choose(VoyageCommand.Left)).AddBinding("<Keyboard>/numpad1");
            Bind("Center", "<Keyboard>/2", () => Choose(VoyageCommand.Center)).AddBinding("<Keyboard>/numpad2");
            Bind("Right", "<Keyboard>/3", () => Choose(VoyageCommand.Right)).AddBinding("<Keyboard>/numpad3");
            Bind("Recover", "<Mouse>/rightButton", () =>
            {
                if (InPractice && Settings.rightClickRecover)
                {
                    Dispatch(VoyageCommand.Recover);
                }
            });
        }

        private InputAction Bind(string key, string binding, Action execute)
        {
            var action = shortcuts.AddAction(key, InputActionType.Button, binding);
            action.performed += _ => execute();
            return action;
        }

        private void OnEnable() => shortcuts.Enable();

        private void OnDisable()
        {
            shortcuts.Disable();
            animating = false;
        }

        private void OnDestroy() => shortcuts?.Dispose();

        private void Choose(VoyageCommand command)
        {
            if (InPractice && Settings.numberKeys)
            {
                Dispatch(command);
            }
        }

        private void ContinueFromSummary()
        {
            if (Step == VoyageStep.NightBrief)
            {
                Exit();
                return;
            }
            Dispatch(VoyageCommand.Next);
        }

        private void Submit()
        {
            if (helpPage.activeSelf)
            {
                ToggleHelp();
                return;
            }

            if (Step == VoyageStep.NightBrief)
            {
                Exit();
                return;
            }

            if (!InPractice || Settings.enterConfirm)
            {
                Dispatch(InPractice ? VoyageCommand.Lower : VoyageCommand.Next);
            }
        }

        private bool TakeInput()
        {
            if (lastFrame == Time.frameCount || animating)
            {
                return false;
            }

            lastFrame = Time.frameCount;
            return true;
        }

        private void Exit()
        {
            if (helpPage.activeSelf)
            {
                ToggleHelp();
                return;
            }
            if (!TakeInput())
            {
                return;
            }

            gameObject.SetActive(false);
            returnToTitle();
        }

        private void ToggleHelp()
        {
            if (!TakeInput())
            {
                return;
            }

            bool show = !helpPage.activeSelf;
            helpPage.SetActive(show);
            sound.PlayOneShot(select, 0.22f);
            if (!show)
            {
                return;
            }

            string task = Step switch
            {
                VoyageStep.Result => "연습 결과를 확인하고 첫째 밤 안내로 넘어가세요.",
                VoyageStep.NightBrief => "첫째 밤 안내입니다. 연습을 다시 하거나 타이틀로 돌아가세요.",
                _ => InPractice ? Objective() : "다음 대사를 읽거나 대화만 건너뛰어 인양을 연습하세요."
            };
            string keys = Settings.numberKeys ? "1, 2, 3 또는 클릭" : "칸 클릭";
            string down = Settings.enterConfirm ? "Enter 또는 내려가기" : "내려가기 클릭";
            string take = Settings.rightClickRecover ? "우클릭 또는 회수하기" : "회수하기 클릭";
            helpBody.text = task + "\n\n칸 선택     " + keys + "\n인양 확정   " + down + "\n짐 회수     " + take +
                "\n\n연습은 3층부터 회수할 수 있습니다.\n행동마다 자동 저장됩니다. Esc로 타이틀에 돌아갈 수 있습니다.";
        }

        private void Dispatch(VoyageCommand command)
        {
            if (helpPage.activeSelf || !TakeInput())
            {
                return;
            }

            var before = State;
            if (InPractice && command >= VoyageCommand.Left && command <= VoyageCommand.Right &&
                before.selectedColumn == (int)command - (int)VoyageCommand.Left)
            {
                ShowPractice();
                return;
            }
            if (!rules.TryExecute(before, command, out var next))
            {
                if (InPractice && command != VoyageCommand.Skip)
                {
                    ShowBlocked(command);
                }
                return;
            }

            // 이동이 끝나기 전에 종료해도 확정한 한 수만 복원한다.
            if (!save.SaveVoyage(next))
            {
                notice.text = save.Error;
                sound.PlayOneShot(warning, 0.3f);
                return;
            }

            notice.text = "";
            if (command == VoyageCommand.Lower)
            {
                BeginHaul(before);
                return;
            }

            sound.PlayOneShot(command == VoyageCommand.Recover ? bank :
                next.step == before.step ? select : confirm, 0.32f);
            ShowStep();
        }

        private void ShowStep()
        {
            bool story = Step <= VoyageStep.Warning;
            storyPage.SetActive(story);
            boardPage.SetActive(InPractice);
            resultPage.SetActive(!story && !InPractice);
            if (story)
            {
                ShowPrologue();
            }
            else if (InPractice)
            {
                ShowPractice();
            }
            else if (Step == VoyageStep.Result)
            {
                ShowPracticeResult();
            }
            else
            {
                ShowNightBrief();
            }
        }
    }
}
