using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;
using AfterRiver.Harvest;

namespace AfterRiver.Presentation
{
    // 타이틀과 같은 1280 x 720 기준. 패널과 40자리는 한 번 만들고 배치만 갱신한다.
    public sealed partial class ShiftController
    {
        private readonly Color ink = new Color32(25, 25, 43, 249);
        private readonly Color paper = new Color32(255, 246, 216, 255);
        private readonly Color quiet = new Color32(201, 194, 190, 255);
        private Color Gold => UiTheme.Get(UiRole.Selected, new Color32(255, 204, 111, 255));
        private Color Mint => UiTheme.Get(UiRole.Safe, new Color32(105, 238, 213, 255));
        private Color Panel => Pref.highContrast ? Color.black : ink;
        private Texture2D atlas, circle, halo, bottle;
        private Font font;
        private CanvasGroup letter;
        private readonly Text[] lightTags = new Text[ShiftProgress.BoardSize];
        private Text trialHint;
        private Text rank, money, count, guide, subtotal, details, attempt;
        private RectTransform fill, example, firstFocus, banner;
        private RawImage nextSoul;
        private GameObject popup, icons, vessel, lessonPanel;
        private readonly Image[] markBacks = new Image[ShiftProgress.BoardSize];
        private Text popupTitle, popupBody;
        private readonly Text[] slotName = new Text[ShiftProgress.MaxSlots], slotValue = new Text[ShiftProgress.MaxSlots];
        private readonly Image[] slots = new Image[ShiftProgress.MaxSlots];
        private readonly RawImage[] charmImages = new RawImage[ShiftProgress.MaxSlots];
        private readonly RawImage[] face = new RawImage[ShiftProgress.BoardSize], shine = new RawImage[ShiftProgress.BoardSize], ring = new RawImage[ShiftProgress.BoardSize];
        private readonly RawImage[] symbols = new RawImage[ShiftProgress.BoardSize];
        private readonly Text[] amounts = new Text[ShiftProgress.BoardSize];
        private readonly Image[] trail = new Image[HaulRules.MaxDirect];
        private readonly Text[] bookNames = new Text[12], bookTips = new Text[12];
        private readonly RawImage[] bookIcons = new RawImage[12];
        private readonly Text[] dots = new Text[ShiftProgress.DailyAttempts];
        private readonly Texture2D[] marks = new Texture2D[3];
        private readonly RawImage[] waves = new RawImage[10], echoes = new RawImage[ShiftProgress.MaxSlots];
        private readonly Text[] knots = new Text[ShiftProgress.MaxSlots];
        private RectTransform mouth;
        private Text stamp;
        private ColorVisionMode palette;
        private bool contrast;
        public bool MatchesTheme(bool highContrast) => palette == UiTheme.Mode && contrast == highContrast;
        private static Vector2 At(float x, float y) => new Vector2(x, -y);

        private RectTransform Place(Transform parent, string label, float x, float y, float w, float h)
        {
            var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.anchoredPosition = At(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var img = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private BlueLanternSkin skin;
        private readonly Image[] slotEdges = new Image[ShiftProgress.MaxSlots];

        private Image Frame(Transform parent, string name, float x, float y, float w, float h,
            LanternPart part = LanternPart.Card)
        {
            var image = Box(parent, name, x, y, w, h, Color.white);
            skin.Dress(image, part);
            return image;
        }

        private Image Window(Transform parent, string name, float x, float y, float w, float h)
        {
            var page = Frame(parent, name, x, y, w, h, LanternPart.Panel);
            skin.HangLanterns(page.rectTransform, h >= 500);
            return page;
        }

        private Image Dialogue(Transform parent, string id)
        {
            var box = Frame(parent, id, 640, 610, 1224, 204, LanternPart.Panel);
            var page = box.transform;
            skin.Add(page, LanternPart.Beam, 612, 5, 1236, 28);
            skin.Add(page, LanternPart.Moon, 612, 4, 20, 18);
            skin.Add(page, LanternPart.Lamp, 16, 55, 48, 60);
            skin.Add(page, LanternPart.Lamp, 1208, 55, 48, 60);
            skin.Add(page, LanternPart.Wave, 52, 166, 60, 24);
            return box;
        }

        private Text Label(Transform parent, string name, string value, float x, float y, float w, int size, Color color, float height = 44)
        {
            var text = Place(parent, name, x, y, w, height).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            return text;
        }

        private RawImage Art(Transform parent, Texture texture, float x, float y, float w, float h)
        {
            var img = Place(parent, texture.name, x, y, w, h).gameObject.AddComponent<RawImage>();
            img.texture = texture;
            img.raycastTarget = false;
            return img;
        }

        private static Rect Cell(int column, int row) => new Rect(column / 12f, (2 - row) / 3f, 1 / 12f, 1 / 3f);

        private Text ButtonAt(Transform parent, string name, string caption, float x, float y, float width, UnityEngine.Events.UnityAction action, bool primary = false)
        {
            var tile = Box(parent, name, x, y, width, 42, Color.white);
            tile.raycastTarget = true;
            var button = tile.gameObject.AddComponent<Button>();
            skin.Bind(button, tile, primary ? LanternPart.Main : LanternPart.Button);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => Play(seal, .13f));
            button.onClick.AddListener(action);
            var text = Label(tile.transform, name + "Text", caption, width / 2, 21, width - 5, 18, paper);
            return text;
        }

        private Texture2D MakePixels(string name, System.Func<int, int, Color> pixel)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    tex.SetPixel(x, y, pixel(x, y));
            tex.Apply(false, true);
            return tex;
        }

        private Color GourdPixel(int x, int y)
        {
            int d = Mathf.Abs(x - 16);
            int r = y > 28 ? 5 : y > 25 ? 3 : y > 22 ? 6 : y > 17 ? 7 : y > 15 ? 5 : y > 13 ? 8 : y > 4 ? 10 : y > 1 ? 7 : 0;
            if (y > 4 && y < 16 && x >= 23 && x <= 25) return new Color32(228, 70, 47, 255);
            if (d >= r) return Color.clear;
            if (y == 16 || y == 15) return new Color32(254, 89, 53, 255);
            if (y == 31 || d == r - 1) return new Color32(94, 42, 29, 255);
            if (x < 13 && y > 7 || y == 29) return new Color32(255, 223, 133, 255);
            return x < 19 ? new Color32(243, 163, 61, 255) : new Color32(188, 91, 38, 255);
        }

        private void BuildView()
        {
            atlas = Resources.Load<Texture2D>("FirstShift/Signs");
            palette = UiTheme.Mode;
            contrast = Pref.highContrast;
            if (atlas.width != data.columns * data.cellPixels || atlas.height != 3 * data.cellPixels)
                throw new System.FormatException("인양 아틀라스 크기 오류");
            atlas.filterMode = FilterMode.Point;
            // 색각 보정이나 흑백에서도 구별할 수 있도록 무늬를 픽셀로 찍는다.
            string[][] pixels = {
                new[] { "0011100","0110000","1110000","1110000","1111001","0111111","0011110" },
                new[] { "0001000","0011100","0110110","1100011","0110110","0011100","0001000" },
                new[] { "0001000","0011100","1111111","0111110","0011100","0110110","0100010" }
            };
            for (int i = 0; i < 3; i++)
            {
                string[] mask = pixels[i];
                marks[i] = MakePixels("Mark", (x, y) => mask[6 - y * 7 / 32][x * 7 / 32] == '1' ? Color.white : Color.clear);
            }
            circle = MakePixels("Knot", (x, y) =>
            {
                float d = (x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f);
                return d > 187 && d < 231 ? Color.white : Color.clear;
            });
            halo = MakePixels("Glow", (x, y) => new Color(1, 1, 1, Mathf.Pow(Mathf.Max(0, 1 - Vector2.Distance(new Vector2(x, y), Vector2.one * 15.5f) / 16), 2)));
            bottle = MakePixels("Gourd", GourdPixel);
            Art(transform, Resources.Load<Texture2D>("FirstShift/River"), 640, 360, 1280, 720);
            Frame(transform, "Header", 640, 46, 1232, 68, LanternPart.Tray);
            skin.Add(transform, LanternPart.Lamp, 49, 45, 28, 35);
            rank = Label(transform, "ShiftRank", "", 168, 46, 194, 18, Gold);
            money = Label(transform, "ShiftPay", "", 407, 38, 292, 19, paper);
            Box(transform, "Track", 407, 61, 262, 5, new Color32(35, 70, 79, 255));
            fill = Box(transform, "Progress", 276, 61, 262, 5, Mint).rectTransform;
            fill.pivot = new Vector2(0, .5f);
            attempt = Label(transform, "Attempts", "남은 인양", 600, 46, 106, 17, quiet);
            for (int i = 0; i < dots.Length; i++)
                dots[i] = Label(transform, "Chance", "◆", 664 + i * 23, 46, 23, 17, Gold);
            ButtonAt(transform, "ShiftBook", "도감", 809, 46, 62, () => ShowPopup(1));
            ButtonAt(transform, "ShiftHelp", "도움말", 889, 46, 82, () => ShowPopup(2));
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            if (Application.isEditor || Debug.isDebugBuild)
                ButtonAt(transform, "ShiftTest", "연쇄 비교", 988, 46, 100, () => ShowPopup(3));
#endif
            var reportLabel = ButtonAt(transform, "ShiftReport", "업무 보고", 1096, 46, 100, OpenReport, true);
            reportLabel.color = Gold;
            reportButton = reportLabel.transform.parent;
            ButtonAt(transform, "ShiftPause", "일시정지", 1201, 46, 94, PauseRiver);
            var field = riverField = Place(transform, "강가", 640, 360, 1280, 720);
            for (int i = 0; i < waves.Length; i++)
            {
                waves[i] = Art(field, circle, 232 + i % 5 * 202, 190 + (i * 3 % 4) * 85, 48, 10);
                waves[i].color = new Color(.45f, .86f, 1, .18f);
            }
            for (int i = 0; i < trail.Length; i++)
            {
                trail[i] = Box(field, "Silk", 0, 0, 1, 3, Gold);
                trail[i].rectTransform.pivot = new Vector2(0, .5f);
                trail[i].enabled = false;
            }
            for (int i = 0; i < face.Length; i++)
            {
                float x = HaulRules.X(i), y = HaulRules.Y(i);
                shine[i] = Art(field, halo, x, y, 92, 86);
                ring[i] = Art(field, circle, x, y, 70, 70);
                face[i] = Art(field, atlas, x, y, 48, 48);
                markBacks[i] = Box(field, "MarkInk", x - 32, y - 15, 18, 18, ink);
                symbols[i] = Art(field, marks[0], x - 32, y - 15, 14, 14);
                priceBacks[i] = Box(field, "Price", x, y + 29, 33, 19, ink);
                lightTags[i] = Label(field, "SoulLight", "", x + 37, y + 16, 24, 16, paper, 22);
                amounts[i] = Label(field, "Fee", "", x, y + 29, 33, 15, paper, 24);
            }
            BuildFirstFocus(field);
            example = Place(field, "FirstStroke", 640, 360, 1280, 720);
            for (int i = 0; i < 3; i++)
                Label(example, "Direction", ">>", HaulRules.X(i) + 68, 152, 52, 18, Gold);
            banner = Frame(transform, "Banner", 640, 557, 973, 38, LanternPart.Tray).rectTransform;
            riverRepeat = BuildRepeatToggle(transform, "RiverRepeat", 1166, 557, out repeatLabel, true);
            guide = Label(banner, "Guidance", "", 0, 0, 0, 18, Gold);
            guide.rectTransform.anchorMin = Vector2.zero;
            guide.rectTransform.anchorMax = Vector2.one;
            guide.rectTransform.sizeDelta = new Vector2(-8, 0);
            ButtonAt(transform, "GearInfo", "장비", 91, 557, 108, OpenSmithy);
            Frame(transform, "Tray", 640, 648, 1232, 122, LanternPart.Tray);
            for (int i = 0; i < slots.Length; i++)
            {
                var tile = Frame(transform, "Charm" + i, 103 + 132 * i, 648, 124, 94, LanternPart.Slot);
                slots[i] = tile;
                slotEdges[i] = skin.Add(tile.transform, LanternPart.Edge, 62, 47, 124, 94);
                skin.Hooks(tile.transform);
                int slot = i;
                tile.raycastTarget = true;
                var inspect = tile.gameObject.AddComponent<Button>();
                skin.Bind(inspect, tile, LanternPart.Slot);
                inspect.navigation = new Navigation { mode = Navigation.Mode.None };
                inspect.onClick.AddListener(() => InspectEquipped(slot));
                charmImages[i] = Art(tile.transform, atlas, 62, 26, 48, 48);
                knots[i] = Label(tile.transform, "Activated", "◆", 106, 16, 24, 15, Gold);
                slotName[i] = Label(tile.transform, "Item", "", 62, 55, 120, 16, paper, 26);
                slotValue[i] = Label(tile.transform, "Value", "", 62, 77, 120, 16, Mint, 26);
            }
            lessonPanel = Place(transform, "FirstLesson", 435, 648, 790, 108).gameObject;
            var lesson = lessonPanel.transform;
            Art(lesson, marks[0], 31, 26, 22, 22).color = Mint;
            Label(lesson, "MoonRule", "첫날은 모두 초승달 무늬입니다. 달토끼부터 오른쪽으로 네 명을 이으세요.", 410, 26, 730, 19, Mint);
            for (int i = 0; i < 2; i++)
            {
                int x = 36 + i * 378;
                var soul = data.spirits[i * 3];
                Art(lesson, atlas, x, 75, 48, 48).uvRect = Cell(soul.col, 0);
                Label(lesson, "LessonName", soul.name + "  " + soul.@base + "닢", x + 103, 74, 142, 18, Gold);
                Label(lesson, "LessonBonus", i == 0 ? "첫 순서면 +1닢" : "초승달 2명 이상 +1닢", x + 265, 74, 202, 17, paper);
            }
            Box(transform, "Divider", 835, 648, 2, 92, quiet);
            count = Label(transform, "SoulCount", "", 1045, 614, 390, 17, quiet);
            subtotal = Label(transform, "Amount", "", 1045, 649, 390, 25, Gold);
            details = Label(transform, "Details", "", 1045, 683, 390, 16, paper);
            BuildSuction();
            vessel = Art(transform, bottle, 0, 0, 64, 64).gameObject;
            mouth = (RectTransform)vessel.transform;
            mouth.pivot = new Vector2(.5f, .96f);
            vessel.SetActive(false);
            for (int i = 0; i < echoes.Length; i++)
            {
                echoes[i] = Art(transform, circle, 640, 356, 210, 76);
                echoes[i].enabled = false;
            }
            stamp = Label(transform, "Posted", "", 640, 310, 420, 29, Gold);
            stamp.enabled = false;
            var trialBand = Box(transform, "TrialBand", 640, 94, 692, 26, new Color32(12, 15, 32, 228));
            trialHint = Label(trialBand.transform, "TrialHint", "", 346, 13, 680, 17, Gold, 26);
            trialBand.gameObject.SetActive(false);
            BuildFeedback();
            BuildCharmAtlas();
            BuildPopup();
            BuildLedger();
            BuildMarket();
            BuildBriefing();
            BuildGear();
            BuildStory();
            BuildVerdict();
            BuildCurtain();
        }

        private void BuildFirstFocus(Transform field)
        {
            firstFocus = Place(field, "FirstHaulFocus", 640, 360, 1280, 720);
            var dimmer = new Color32(2, 9, 21, 199);
            // 사각형 네 장으로 첫 줄의 안내 영역만 남긴다. 마스크용 재질은 필요 없다.
            float left = HaulRules.X(0) - 62;
            float right = HaulRules.X(HaulRules.HandLimit - 1) + 62;
            float center = (left + right) / 2;
            float width = right - left;
            Box(firstFocus, "North", 640, 91, 1280, 22, dimmer);
            Box(firstFocus, "South", 640, 370, 1280, 336, dimmer);
            Box(firstFocus, "West", left / 2, 152, left, 100, dimmer);
            Box(firstFocus, "East", (right + 1280) / 2, 152, 1280 - right, 100, dimmer);
            Box(firstFocus, "Top", center, 102, width, 2, Gold);
            Box(firstFocus, "Bottom", center, 202, width, 2, Gold);
            Box(firstFocus, "Left", left, 152, 2, 102, Gold);
            Box(firstFocus, "Right", right, 152, 2, 102, Gold);
            nextSoul = Art(firstFocus, circle, HaulRules.X(0), HaulRules.Y(0), 76, 76);
            nextSoul.color = Gold;
        }

        private void BuildPopup()
        {
            popup = Box(transform, "Index", 640, 360, 1280, 720, new Color32(0, 9, 20, 195)).gameObject;
            popup.GetComponent<Image>().raycastTarget = true;
            Window(popup.transform, "Paper", 640, 360, 1080, 540);
            popupTitle = Label(popup.transform, "Heading", "", 640, 144, 990, 27, Gold);
            popupBody = Label(popup.transform, "Instructions", "", 640, 330, 1010, 20, paper, 302);
            icons = Place(popup.transform, "Entries", 640, 360, 1280, 720).gameObject;
            for (int i = 0; i < 12; i++)
            {
                int x = 292 + 348 * (i % 3), y = 216 + 86 * (i / 3);
                int slot = i;
                var card = Frame(icons.transform, "TaleEntry" + i, x, y, 336, 76);
                card.raycastTarget = true;
                var read = card.gameObject.AddComponent<Button>();
                skin.Bind(read, card, LanternPart.Card);
                read.navigation = new Navigation { mode = Navigation.Mode.None };
                read.onClick.AddListener(() => ReadTale(slot));
                bookIcons[i] = Art(icons.transform, atlas, x - 134, y, 48, 48);
                bookNames[i] = Label(icons.transform, "Name", "", x + 26, y - 13, 278, 19, Gold);
                bookTips[i] = Label(icons.transform, "Rule", "", x + 26, y + 15, 278, 16, paper);
            }
            openItems = ButtonAt(popup.transform, "BookItems", "물품 도감", 1055, 143, 162, OpenCatalogue).transform.parent;
            ButtonAt(popup.transform, "Dismiss", "돌아가기", 640, 574, 180, ClosePopup);
#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
            testOptions = Place(popup.transform, "Loadouts", 640, 360, 1280, 720).gameObject;
            int[] sizes = { 0, 1, 4, 5, 6, -1 };
            for (int i = 0; i < sizes.Length; i++)
            {
                int n = sizes[i];
                ButtonAt(testOptions.transform, "Test" + n, n < 0 ? "본편 복귀" : n + "개", 240 + 160 * i, 480, 146, () => TryLoadout(n));
            }
#endif
            BuildTales();
            popup.SetActive(false);
        }
    }
}
