using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private GameObject marketGuide;
        private Text marketGuideNote;

        private void BuildMarketGuide()
        {
            marketGuide = Overlay("MarketGuide");
            var panel = Window(marketGuide.transform, "ShopLesson", 640, 365, 886, 528).transform;
            Label(panel, "GuideHeading", "저승 장터 이용법", 443, 53, 804, 29, Gold, 56);
            marketGuideNote = Label(panel, "TakeHome", "", 443, 105, 820, 20, Mint);
            ExplainTrade(panel, 0, 1, "구매와 장착", $"가격을 누르면 바로 장착됩니다. 수습 차사는 {ShiftProgress.StartingSlots}개까지 지닐 수 있습니다.\n칸이 가득 차면 한 개를 반납해야 합니다. 반납한 물품은 환불되지 않습니다.");
            ExplainTrade(panel, 1, 7, "품삯 보너스", "달빗은 초승달 2명 이상, 솔잎은 병을 직접 가득 채울 때 발동합니다.\n둘 다 발동하면 품삯이 20% 오릅니다.  13닢 → 15닢");
            ExplainTrade(panel, 2, 0, "진열 교체", $"하루 한 번 {MarketRules.RefreshCost}닢을 내면 진열된 물품 {ShiftProgress.StockSize}개가 바뀝니다. 구매는 별도입니다.\n아무것도 사지 않고 이튿날 출근해도 남은 명전은 그대로 가져갑니다.");
            ButtonAt(panel, "CloseMarketGuide", "장터 둘러보기", 443, 471, 266, CloseMarketGuide);
        }

        private void ExplainTrade(Transform panel, int row, int id, string heading, string body)
        {
            int y = 185 + row * 98;
            Frame(panel, "GuideRow", 443, y, 818, 90);
            if (id > 0)
            {
                var item = data.charms[id - 1];
                Art(panel, atlas, 115, y - 13, 44, 44).uvRect = Cell(item.col, item.row);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    Box(panel, "Coin", 115, y - i * 10, 32, 8, new Color32(180, 103, 39, 255));
                    Box(panel, "CoinRim", 115, y - i * 10 - 3, 32, 4, Gold);
                }
            }
            Label(panel, "Topic", heading, 115, y + 21, 158, 17, Gold);
            Label(panel, "ShopTip", body, 523, y, 648, 16, paper, 82).alignment = TextAnchor.MiddleLeft;
        }

        private void ShowMarketGuide()
        {
            marketGuideNote.text = $"할당을 내고 남은 명전으로 물품을 살 수 있습니다.     보유 {state.wallet}닢";
            marketGuide.SetActive(true);
            inputFrame = Time.frameCount;
        }

        private void CloseMarketGuide()
        {
            if (step != Step.Market || !marketGuide.activeSelf || inputFrame == Time.frameCount) return;
            var next = state.Copy();
            next.tutorialRun = false;
            if (!SaveProgress(next)) return;
            marketGuide.SetActive(false);
        }

        // 기존 강림차사와 같은 8칸 규격. 꼬리와 귀의 움직임, 눈 깜박임, 말하는 입을 한 장에 담는다.
        private static Texture2D CreateMerchantAtlas()
        {
            const int width = 40, height = 44;
            var atlas = new Texture2D(width * 8, height, TextureFormat.RGBA32, false)
            {
                name = "FoxTrader",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height * 8];
            Color32 ink = new(22, 18, 38, 255), rust = new(166, 55, 38, 255), fur = new(241, 122, 51, 255);
            Color32 gold = new(255, 194, 81, 255), cream = new(255, 230, 168, 255), red = new(222, 52, 43, 255);
            Color32 teal = new(37, 119, 111, 255), dark = new(22, 58, 72, 255), jade = new(85, 188, 149, 255);
            for (int frame = 0; frame < 8; frame++)
            {
                int tick = frame % 4;
                int lift = tick == 1 ? 1 : 0;
                void Rect(int x, int y, int w, int h, Color32 tint)
                {
                    for (int j = y; j < y + h; j++)
                        for (int i = x; i < x + w; i++)
                            pixels[((height - 1 - j) * 8 + frame) * width + i] = tint;
                }

                // 왼쪽에서 말려 올라오는 흰 꼬리 끝.
                for (int y = 0; y < 20; y++)
                {
                    int x = 5 + (y - 5) * (y - 5) / 17 + (y < 7 ? lift : 0);
                    int r = Mathf.Min(4, y / 2);
                    Rect(x - r, 19 + y, r * 2 + 2, 1, ink);
                    Rect(x - r + 1, 19 + y, r * 2, 1, y < 6 ? cream : y < 16 ? fur : rust);
                }
                for (int y = 0; y < 17; y++)
                {
                    int r = 9 + Mathf.Min(5, y / 2);
                    Rect(21 - r, 24 + y, 2 * r, 1, ink);
                    Rect(23 - r, 24 + y, 2 * r - 4, 1, dark);
                    if (y < 11) Rect(24 - r, 24 + y, 2 * r - 6, 1, teal);
                }
                for (int y = 0; y < 8; y++)
                {
                    Rect(13 + y, 26 + y, 3, 1, jade);
                    Rect(27 - y, 26 + y, 3, 1, cream);
                    Rect(13 - y / 2, 28 + y, 2, 1, dark);
                    Rect(29 + y / 2, 28 + y, 2, 1, dark);
                }
                Rect(15, 34, 13, 3, rust);
                Rect(20, 33, 4, 4, gold);
                Rect(21, 34, 2, 2, dark);
                Rect(11, 35, 4, 3, cream);
                Rect(28, 35, 4, 3, cream);
                Rect(14, 40, 5, 2, rust);
                Rect(24, 40, 5, 2, rust);
                for (int side = 0; side < 2; side++)
                {
                    for (int y = 0; y < 12; y++)
                    {
                        int x = side == 0 ? 9 + y / 4 : 31 - y - y / 4;
                        int h = y + 3 + (side == 0 && tick == 2 ? 1 : 0);
                        Rect(x, h, y + 3, 1, ink);
                        if (y > 1) Rect(x + 1, h, y + 1, 1, fur);
                        if (y > 4) Rect(x + 3, h, y - 4, 1, rust);
                    }
                }
                for (int y = 0; y < 18; y++)
                {
                    int r = y < 5 ? 7 + y : y <= 11 ? 11 : 11 - (y - 11);
                    Rect(22 - r, 10 + y, 2 * r, 1, ink);
                    Rect(23 - r, 10 + y, 2 * r - 2, 1, y > 10 ? cream : fur);
                }
                Rect(12, 13, 20, 2, rust);
                Rect(21, 12, 3, 3, gold);
                for (int side = 0; side < 2; side++)
                {
                    int x = 15 + side * 11;
                    Rect(x - 1, 18, 5, 1, ink);
                    if (tick != 3)
                    {
                        Rect(x, 17, 3, 3, ink);
                        Rect(x + 1, 17, 1, 2, gold);
                    }
                    Rect(x - 1, 21, 4, 1, red);
                    Rect(x, 22, 3, 1, rust);
                }
                Rect(21, 21, 3, 2, ink);
                Rect(22, 23, 1, 1, ink);
                Rect(20, 24, 5, frame >= 4 ? 2 : 1, ink);
                if (frame >= 4) Rect(21, 25, 3, 1, red);
                Rect(11, 24 + lift, 2, 5, gold);
                Rect(10, 28 + lift, 4, 4, gold);
                Rect(11, 29 + lift, 2, 2, dark);
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(false, true);
            return atlas;
        }
    }
}
