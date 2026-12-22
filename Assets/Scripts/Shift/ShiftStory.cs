using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        // 첫날에만 쓰는 큰 이미지와 연쇄 음원은 입항 중 미리 읽는다.
        public static ResourceRequest[] Preload()
        {
            string[] names = { "River", "Signs", "MoonGate", "Magistrate", "Brush0", "Brush1", "Brush2", "Skiff", "Ferry",
                "Arrive", "Gather", "Seal", "Purse", "JudgmentStamp", "String0", "String1", "String2", "String3", "String4",
                "String5", "Drop0", "Drop1", "Drop2", "Drop3" };
            var requests = new ResourceRequest[names.Length];
            for (int i = 0; i < names.Length; i++)
                requests[i] = Resources.LoadAsync("FirstShift/" + names[i]);
            return requests;
        }

        private const string OpeningCommand = "고개를 들어라. 네 이름이 이 명부에 보이느냐.";
        private static readonly string[] orders =
        {
            OpeningCommand,
            "저승문을 넘지 못한 넋을 거둬라.\n한 놈을 넘길 때마다 네 앞으로 품삯이 찍힌다.",
            "이 호리병을 받아라. 한 번에 넷까지 담긴다.\n강에 손을 뻗을 기회는 하루 다섯 번이다.",
            "오늘 바칠 몫은 서른여섯 닢이다.\n한 닢이라도 모자라면 내 손으로 네 목을 벤다.",
            "맨 왼쪽 달토끼부터 오른쪽으로 넷을 거둬라.\n마지막 갓선비까지 잇기 전엔 손을 떼지 마라."
        };

        private static readonly string[] greeting =
        {
            "이보게, 자네 신입인가?",
            "그 호리병은 강림 나리가 내준 게로군.\n첫날부터 목이 붙어 돌아오다니, 제법이야.",
            "난 저승 장터에서 좌판을 벌이는 여우일세.\n내일도 무사히 돌아오고 싶거든, 내 가게에 들르게."
        };

        private string[] dialogue;
        private bool isMerchant, isDailyStory;
        private bool NeedsDailyStory => !state.dailyStoryRead && !state.orderPending &&
            (state.briefingPending || day == 1 && state.CanHaul && state.actionId == 0 && !state.IsChoosing);
        private RawImage memory, memoryLight;
        private int[] storySouls;
        private string[] tales;
        private int taleCount;
        private int LineCount => isDailyStory ? taleCount : isMerchant || state.tutorialRun ? dialogue.Length : dialogue.Length - 1;
        private Texture2D magistrate, merchant;
        private Text speaker, chapter;
        private HarborOpening harbor;
        private readonly Sprite[] poses = new Sprite[8];
        private RawImage officer;
        private Image reaper;
        private readonly AudioClip[] strokes = new AudioClip[3];
        private AudioSource writing;
        private int letters;
        private float nextLetter;
        private bool IsTyping => letters < dialogue[page].Length;

        private CanvasGroup conversation, contents;
        private Image shade;
        private RawImage gift, giftLight;

        private void BuildCurtain()
        {
            // CanvasGroup 전체에 투명도를 걸면 뒤의 장부까지 비친다. 가림막 아래에서 화면을 바꾼다.
            var holder = Place(transform, "Contents", 640, 360, 1280, 720);
            while (transform.GetChild(0) != holder)
                transform.GetChild(0).SetParent(holder, false);
            contents = holder.gameObject.AddComponent<CanvasGroup>();
            shade = Box(transform, "NightFade", 640, 360, 1280, 720, Color.clear);
        }

        private void Shade(float t)
        {
            float alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(2 * t - 1));
            shade.color = new Color(.016f, .042f, .093f, alpha);
            shade.raycastTarget = t < 1;
        }
        private RawImage boat, boatLight, moonlight;
        private readonly RawImage[] fires = new RawImage[9];
        private Text storyLine;
        private GameObject skipStory;
        private int page;
        private float storyTime, lineTime;
        private const float SailingTime = 2.55f;

        private void BuildStory()
        {
            letter = Place(transform, "Order", 640, 360, 1280, 720).gameObject.AddComponent<CanvasGroup>();
            Transform stage = letter.transform;
            var gate = Art(stage, Resources.Load<Texture2D>("FirstShift/MoonGate"), 640, 360, 1280, 720);
            gate.raycastTarget = true;
            gate.color = new Color(.67f, .62f, .73f);
            writing = Channel(effects);
            for (int i = 0; i < strokes.Length; i++)
                strokes[i] = Resources.Load<AudioClip>("FirstShift/Brush" + i);
            moonlight = Art(stage, halo, 676, 386, 420, 300);
            for (int i = 0; i < fires.Length; i++)
            {
                fires[i] = Art(stage, halo, 640, 500, 52, 64);
                var spark = Box(fires[i].transform, "Wick", 26, 32, 5, 7, paper);
                spark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            boat = Art(stage, Resources.Load<Texture2D>("FirstShift/Skiff"), 640, 500, 240, 96);
            boatLight = Art(boat.transform, halo, 105, 33, 155, 124);
            Box(stage, "Night", 640, 32, 1280, 64, new Color32(7, 14, 33, 230));
            chapter = Label(stage, "Chapter", "첫날    /    삼도천 나루", 212, 32, 390, 22, Gold);
            skipStory = ButtonAt(stage, "SkipStory", "대화 건너뛰기", 1142, 32, 200, SkipStory).transform.parent.gameObject;
            conversation = Place(stage, "Conversation", 640, 360, 1280, 720).gameObject.AddComponent<CanvasGroup>();
            Transform panel = conversation.transform;
            magistrate = Resources.Load<Texture2D>("FirstShift/Magistrate");
            tales = new string[data.spirits.Length];
            storySouls = new int[tales.Length];
            memoryLight = Art(panel, halo, 248, 310, 440, 420);
            memory = Art(panel, atlas, 248, 310, 240, 240);
            officer = Art(panel, magistrate, 243, 329, 360, 396);
            reaper = Box(panel, "SilentReaper", 1044, 349, 256, 320, Color.white);
            for (int i = 0; i < poses.Length; i++) poses[i] = harbor.GetReaperPose(i);
            reaper.sprite = poses[0];
            giftLight = Art(panel, halo, 640, 405, 186, 186);
            giftLight.color = new Color(1, .77f, .25f, .84f);
            gift = Art(panel, bottle, 640, 405, 96, 96);
            var message = Box(panel, "DialoguePanel", 640, 614, 1280, 212, new Color32(4, 8, 22, 244));
            message.raycastTarget = true;
            var advance = message.gameObject.AddComponent<Button>();
            advance.navigation = new Navigation { mode = Navigation.Mode.None };
            advance.transition = Selectable.Transition.None;
            advance.onClick.AddListener(AdvanceStory);
            Box(panel, "GoldLine", 640, 510, 1280, 3, new Color32(150, 78, 55, 255));
            Frame(panel, "NamePlate", 212, 509, 244, 48);
            speaker = Label(panel, "Speaker", "강림차사", 212, 509, 238, 24, Gold);
            storyLine = Label(panel, "Dialogue", "", 545, 618, 892, 26, paper, 128);
            storyLine.alignment = TextAnchor.MiddleLeft;
            storyLine.lineSpacing = 1.25f;
            ButtonAt(panel, "BeginShift", "다음", 1112, 653, 168, AdvanceStory);
        }

        private void PrepareStory()
        {
            isDailyStory = isMerchant = false;
            memory.enabled = memoryLight.enabled = false;
            officer.enabled = true;
            storyLine.fontSize = 26;
            dialogue = orders;
            officer.texture = magistrate;
            speaker.text = "강림차사";
            chapter.text = "첫날    /    삼도천 나루";
            letter.gameObject.SetActive(hasOrder);
            letter.alpha = 1;
            conversation.gameObject.SetActive(false);
            skipStory.SetActive(false);
            storyTime = 0;
            page = 0;
            if (hasOrder) AnimateRiver(0);
        }

        private void PrepareDailyStory()
        {
            if (!NeedsDailyStory)
            {
                if (state.briefingPending) ShowBriefing();
                return;
            }

            CollectTodaysTales();
            if (taleCount == 0)
            {
                if (state.briefingPending) ShowBriefing();
                return;
            }
            isMerchant = false;
            isDailyStory = true;
            dialogue = tales;
            officer.enabled = false;
            memory.enabled = memoryLight.enabled = true;
            storyLine.fontSize = 23;
            letter.alpha = 1;
            letter.gameObject.SetActive(true);
            storyTime = SailingTime;
            ShowLine(0);
        }

        private void CollectTodaysTales()
        {
            taleCount = 0;
            for (int i = 0; i < data.spirits.Length; i++)
            {
                var soul = data.spirits[i];
                if (soul.firstDay != day || string.IsNullOrEmpty(soul.tale)) continue;
                storySouls[taleCount] = i;
                tales[taleCount++] = soul.tale;
            }
        }

        private void ShowMemory()
        {
            int id = storySouls[page];
            var soul = data.spirits[id];
            chapter.text = $"{day}일차    /    나루에 든 넋";
            speaker.text = soul.name;
            memory.uvRect = Cell(soul.col, soul.row);
            memoryLight.color = MarkTint(id);
            if (page > 0) Play(drops[id % drops.Length], .18f);
        }

        private void CallMerchant()
        {
            isDailyStory = false;
            memory.enabled = memoryLight.enabled = false;
            officer.enabled = true;
            storyLine.fontSize = 26;
            isMerchant = true;
            dialogue = greeting;
            if (merchant == null) merchant = CreateMerchantAtlas();
            officer.texture = merchant;
            speaker.text = "여우 상인";
            chapter.text = "첫날    /    나루의 손님";
            step = Step.Order;
            storyTime = SailingTime;
            letter.gameObject.SetActive(true);
            harbor.PlayScore(HarborOpening.Score.Market);
            ShowLine(0);
        }

        private void UpdateCrossing(float delta)
        {
            timer += delta;
            float duration = hasOrder ? SailingTime : .72f;
            float t = Fade ? Mathf.Clamp01(timer / duration) : 1;
            float fade = Mathf.Clamp01(t * (hasOrder ? 2.04f : 1));
            Shade(fade);
            contents.alpha = fade >= .5f ? 1 : 0;
            if (fade >= .5f && hideTitle != null)
            {
                hideTitle();
                hideTitle = null;
            }
            if (hasOrder)
            {
                storyTime = t * SailingTime;
                AnimateRiver(Mathf.Clamp01((t - .26f) / .74f));
            }
            if (t < 1) return;
            layer.interactable = true;
            inputFrame = Time.frameCount;
            step = hasOrder || isDailyStory ? Step.Order : Step.Ready;
            // 완주 기록은 ShowBoard에서 연출을 열었다. 정산 창이 그 위에 다시 뜨지 않게 한다.
            if (closing) return;
            if (hasOrder || isDailyStory) ShowLine(0);
            else if (state.IsChoosing) ShowBottle();
            else if (state.report == AfterRiver.Saves.ReportStage.Market) ShowMarket(false);
            else if (state.report != AfterRiver.Saves.ReportStage.River && !state.IsExecuted)
                DisplayReport(false);
        }

        private void AnimateRiver(float crossingProgress)
        {
            float time = Motion ? storyTime : 0;
            float distance = Mathf.SmoothStep(0, 1, crossingProgress);
            boat.rectTransform.anchoredPosition = At(306 + 343 * distance + Mathf.Sin(time * .5f) * 18,
                598 - 141 * distance + 4 * Mathf.Sin(time * 2.5f));
            boat.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, .86f, distance);
            boatLight.color = new Color(1, .48f, .08f, .68f + Mathf.Sin(time * 8) * .09f);
            moonlight.color = new Color(1, .48f, .19f, .42f + Mathf.Sin(time * 2) * .15f);
            for (int i = 0; i < fires.Length; i++)
            {
                float f = Mathf.Repeat(time * .082f + i * .374f, 1);
                float x = Mathf.Lerp(40 + i * 149, 677, f) + Mathf.Sin(i + 2 * time) * 17;
                float y = Mathf.Lerp(593, 350, f) + Mathf.Sin(i * 3 + time * 2.7f) * 18;
                fires[i].rectTransform.anchoredPosition = At(x, y);
                fires[i].rectTransform.localScale = Vector3.one * Mathf.Sin(f * Mathf.PI);
                fires[i].color = i % 3 == 0 ? Gold : Mint;
            }
        }

        private void ShowLine(int index)
        {
            page = index;
            lineTime = 0;
            inputFrame = Time.frameCount;
            writing.Stop();
            letters = 0;
            nextLetter = index == 0 && Fade ? .38f : .02f;
            storyLine.text = "";
            skipStory.SetActive(!isMerchant || page + 1 < LineCount);
            if (isDailyStory) ShowMemory();
            gift.enabled = giftLight.enabled = !isDailyStory && !isMerchant && (page == 2 || page == 3);
            if (!isDailyStory && !isMerchant && page == 2) Play(drops[2], .24f);
            conversation.gameObject.SetActive(true);
            AnimateConversation(0);
        }

        private void AnimateConversation(float dt)
        {
            lineTime += dt;
            storyTime += dt;
            AnimateRiver(1);
            float reveal = Fade ? Mathf.SmoothStep(0, 1, (storyTime - SailingTime) / .45f) : 1;
            if (isMerchant) letter.alpha = reveal;
            conversation.alpha = reveal;
            if (gift.enabled)
            {
                float flight = !Motion || page == 3 ? 1 : Mathf.SmoothStep(0, 1, lineTime / 1.35f);
                var position = At(410 + 442 * flight, 421 - Mathf.Sin(flight * Mathf.PI) * 137);
                gift.rectTransform.anchoredPosition = giftLight.rectTransform.anchoredPosition = position;
                gift.rectTransform.localRotation = Quaternion.Euler(0, 0, Motion ? -14 + flight * 24 : 0);
            }
            RevealLetters();
            int tick = Motion ? (int)(storyTime * 6) : 0;
            int frame = tick % 23 == 14 ? 3 : tick % 3;
            if (IsTyping && Motion && letters % 4 != 0) frame += 4;
            officer.uvRect = new Rect(frame / 8f, 0, .125f, 1);
            float sway = Motion ? Mathf.Round(Mathf.Sin(storyTime * 2) * 3) : 0;
            if (isDailyStory)
            {
                float rise = Motion ? 1 - Mathf.SmoothStep(0, 1, lineTime / .48f) : 0;
                memory.rectTransform.anchoredPosition = memoryLight.rectTransform.anchoredPosition =
                    At(248, 313 + sway * 3 + 46 * rise);
                memory.color = new Color(1, 1, 1, 1 - rise);
                memoryLight.rectTransform.localScale = Vector3.one * (1 + sway * .025f);
            }
            officer.rectTransform.anchoredPosition = At(240 - 44 * (1 - reveal), 324 + sway);
            reaper.sprite = poses[tick % poses.Length];
            reaper.rectTransform.anchoredPosition = At(1044 + 44 * (1 - reveal), 351 - sway);
        }

        private void RevealLetters()
        {
            if (!IsTyping || lineTime < nextLetter) return;
            string line = dialogue[page];
            char glyph = line[letters++];
            while (letters < line.Length && char.IsWhiteSpace(line[letters])) letters++;
            bool pause = glyph == '.' || glyph == '?' || glyph == ',';
            nextLetter = lineTime + (pause ? .24f : .052f);
            if (!pause && !effects.mute) writing.PlayOneShot(strokes[letters % 3], .32f);
            if (IsTyping) storyLine.text = line.Substring(0, letters);
            else CompleteLine();
        }

        private void CompleteLine()
        {
            letters = dialogue[page].Length;
            storyLine.text = dialogue[page];
        }

        private void AdvanceStory()
        {
            if (step != Step.Order || inputFrame == Time.frameCount) return;
            if (IsTyping)
            {
                writing.Stop();
                CompleteLine();
                inputFrame = Time.frameCount;
                return;
            }
            if (page + 1 == LineCount) Begin();
            else ShowLine(page + 1);
        }

        private void SkipStory()
        {
            if (step != Step.Order || inputFrame == Time.frameCount) return;
            Begin(true);
        }

        private void UpdateLanding(float dt)
        {
            timer += dt;
            if (isMerchant)
            {
                letter.alpha = Fade ? 1 - Mathf.SmoothStep(0, 1, timer / .4f) : 0;
                if (letter.alpha > 0) return;
                letter.gameObject.SetActive(false);
                DisplayReport(false);
                return;
            }
            float t = Fade ? Mathf.Clamp01(timer / .95f) : 1;
            Shade(t);
            if (t >= .5f && letter.gameObject.activeSelf)
            {
                letter.gameObject.SetActive(false);
                if (state.briefingPending) ShowBriefing();
            }
            if (t < 1) return;
            isDailyStory = false;
            step = Step.Ready;
            inputFrame = Time.frameCount;
        }
    }
}
