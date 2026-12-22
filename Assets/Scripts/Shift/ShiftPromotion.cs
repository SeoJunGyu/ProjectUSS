using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private RectTransform scroll, upperRod, lowerRod, sealFace;
        private CanvasGroup scrollInk, rankButton;
        private Texture2D silk;
        private RawImage edict, redMist;
        private readonly RawImage[] deathLights = new RawImage[18];
        private AudioClip decreeSound;
        private bool hasStamped;

        private void BuildPromotion()
        {
            promotion = Overlay("Promotion");
            promotion.GetComponent<Image>().color = new Color32(1, 5, 14, 234);
            decreeSound = Resources.Load<AudioClip>("FirstShift/Decree");
            var stage = promotion.transform;
            redMist = Art(stage, halo, 640, 335, 1290, 900);
            for (int i = 0; i < deathLights.Length; i++)
                deathLights[i] = Art(stage, halo, 0, 0, 39, 56);

            scroll = Place(stage, "Appointment", 640, 360, 880, 520);
            silk = MakeSilk();
            edict = Art(scroll, silk, 440, 260, 808, 488);
            edict.rectTransform.pivot = new Vector2(.5f, 1);
            var page = Place(scroll, "ScrollInk", 440, 260, 880, 520);
            scrollInk = page.gameObject.AddComponent<CanvasGroup>();
            Color brush = new Color32(50, 25, 23, 255);
            Color vermilion = new Color32(135, 32, 27, 255);
            Label(page, "Office", "저   승   명   부", 440, 93, 530, 19, vermilion);
            Box(page, "CinnabarLine", 440, 124, 622, 3, vermilion);
            promotionTitle = Label(page, "RankTitle", "", 440, 181, 712, 32, brush, 65);
            promotionDetail = Label(page, "PromotionReward", "", 440, 273, 704, 22, brush, 95);
            Label(page, "DecreeEnd", "그 이름을 붉은 먹으로 새기노라.", 440, 358, 582, 20, vermilion);
            sealFace = Box(page, "RankStamp", 718, 379, 86, 86, vermilion).rectTransform;
            sealFace.localRotation = Quaternion.Euler(0, 0, -7);
            Box(sealFace, "Edge", 43, 43, 78, 78, paper);
            Box(sealFace, "Seal", 43, 43, 72, 72, vermilion);
            promotionSeal = Label(sealFace, "OfficialSeal", "승 진", 43, 43, 72, 23, paper, 64);
            rankButton = ButtonAt(page, "AcceptRank", "장터 둘러보기", 440, 426, 268, ClosePromotion)
                .transform.parent.gameObject.AddComponent<CanvasGroup>();
            upperRod = BuildRod(scroll);
            lowerRod = BuildRod(scroll);
        }

        private RectTransform BuildRod(Transform parent)
        {
            var shaft = Box(parent, "Lacquer", 440, 0, 898, 22, new Color32(43, 17, 19, 255)).rectTransform;
            Box(shaft, "Wood", 449, 8, 884, 12, new Color32(133, 49, 27, 255));
            Box(shaft, "Light", 449, 6, 884, 4, new Color32(219, 124, 65, 255));
            foreach (int x in new[] { 22, 876 })
            {
                Box(shaft, "Brass", x, 11, 30, 38, new Color32(110, 62, 22, 255));
                Box(shaft, "Brass", x, 9, 22, 30, new Color32(235, 174, 83, 255));
                Box(shaft, "Brass", x, 5, 14, 8, paper);
            }
            return shaft;
        }

        private Texture2D MakeSilk()
        {
            const int width = 202, height = 122;
            var cloth = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = "Silk", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
                float noise = Mathf.PerlinNoise(x * .21f, y * .31f) * .22f + (x * 13 + y * 37) % 7 * .011f;
                Color dye = Color.Lerp(new Color32(244, 214, 154, 255), new Color32(156, 98, 48, 255),
                    noise + .64f * Mathf.Exp(-edge / 9f));
                if (edge < 6) dye = (x + y) % 5 == 0 ? new Color32(155, 73, 33, 255) : new Color32(93, 33, 27, 255);
                if (edge == 1 || edge == 5) dye = new Color32(237, 160, 65, 255);
                if (edge == 9) dye = new Color32(125, 60, 32, 255);
                pixels[x + width * y] = dye;
            }
            cloth.SetPixels32(pixels);
            cloth.Apply(false, true);
            return cloth;
        }

        private void ShowPromotion()
        {
            promotionTitle.text = $"{day + 1}일차부터 {state.Rank} 차사로 임명한다";
            promotionDetail.text = $"물품 칸   {state.Slots - 1}칸 → {state.Slots}칸\n지금부터 새 칸에 물품을 장착할 수 있습니다.";
            promotion.SetActive(true);
            sealTime = 0;
            hasStamped = false;
            Play(Motion ? decreeSound : taxSeal, .62f);
            UpdatePromotion(0);
            inputFrame = Time.frameCount;
        }

        private void UpdatePromotion(float dt)
        {
            sealTime = Motion ? sealTime + dt : 2.2f;
            float t = sealTime;
            float fall = Mathf.SmoothStep(0, 1, t / .48f);
            float open = Mathf.SmoothStep(0, 1, (t - .48f) / .94f);
            float h = 32 + open * 456;
            scroll.anchoredPosition = At(640, 360 - (1 - fall) * 482 + 26 * Mathf.Sin(fall * Mathf.PI));
            scroll.localRotation = Quaternion.Euler(0, 0, -12 * (1 - fall));
            upperRod.anchoredPosition = At(440, 16);
            lowerRod.anchoredPosition = At(440, 16 + h);
            edict.rectTransform.anchoredPosition = At(440, 16);
            edict.rectTransform.sizeDelta = new Vector2(808, h);
            edict.uvRect = new Rect(0, 1 - h / 488, 1, h / 488);
            scrollInk.alpha = Mathf.SmoothStep(0, 1, (t - 1.16f) / .28f);
            float strike = Mathf.Clamp01((t - 1.35f) / .13f);
            sealFace.localScale = Vector3.one * (strike == 0 ? 0 : 1 + 1.1f * (1 - strike));
            if (!hasStamped && t >= 1.48f)
            {
                hasStamped = true;
                if (Motion && t < 1.75f) Play(taxSeal, .47f);
            }
            rankButton.alpha = Mathf.Clamp01((t - 1.59f) / .28f);
            rankButton.interactable = rankButton.alpha >= 1;
            redMist.color = new Color(.94f, .08f, .015f, .38f + .48f * Mathf.Exp(-Mathf.Abs(t - 1.48f) * 6));
            for (int i = 0; i < deathLights.Length; i++)
            {
                float a = Mathf.Repeat(.18f * t + i * .413f, 1);
                float x = 640 + (i % 2 == 0 ? -1 : 1) * (426 + i * 61 % 185 + 16 * Mathf.Sin(t * 3 + i));
                deathLights[i].rectTransform.anchoredPosition = At(x, 690 - a * 628);
                deathLights[i].color = new Color(1, .24f, .07f, Mathf.Sin(a * Mathf.PI) * .78f);
            }
        }

        private void ClosePromotion()
        {
            if (!promotion.activeSelf || inputFrame == Time.frameCount) return;
            if (!rankButton.interactable)
            {
                UpdatePromotion(2);
                return;
            }
            var next = state.Copy();
            next.promotionPending = false;
            if (!SaveProgress(next)) return;
            promotion.SetActive(false);
        }
    }
}
