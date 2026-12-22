using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private RectTransform marketEntry, reportExit;
        private Transform openItems;
        private Text ledgerRank, shopMoney, shopRank, shopHint, refreshText, leaveText, choosePrompt;
        private GameObject stall, catalogue, replacement;
        private RectTransform counter;
        private RawImage parcel;
        private readonly RawImage[] wares = new RawImage[6], worn = new RawImage[6], entries = new RawImage[12];
        private readonly Text[] wareNames = new Text[6], requirements = new Text[6], prices = new Text[6];
        private readonly Text[] belongings = new Text[6], swapLabels = new Text[6], entriesTitle = new Text[12], entriesRule = new Text[12];
        private readonly RectTransform[] lanterns = new RectTransform[2];
        private Text pageLabel, restockBalance;
        private GameObject restockPanel;
        private float ShelfX(int i) => 258 + 382 * (i % 3);
        private float ShelfY(int i) => 177 + 145 * (i / 3);
        private float BagX(int i) => 180 + 184 * i;

        private void BuildMarket()
        {
            stall = Overlay("NightMarket");
            stall.GetComponent<Image>().color = new Color32(2, 8, 19, 251);
            counter = Place(stall.transform, "Stall", 640, 360, 1280, 720);
            Art(counter, Resources.Load<Texture2D>("FirstShift/River"), 640, 360, 1280, 720);
            Box(counter, "Dusk", 640, 360, 1280, 720, new Color32(4, 11, 26, 173));
            Box(counter, "Lintel", 640, 19, 1280, 38, new Color32(83, 42, 37, 255));
            for (int i = 0; i < 32; i++)
            {
                Box(counter, "Tile", 20 + i * 40, 12, 38, 24, new Color32(29, 46, 60, 255));
                Box(counter, "TileRim", 20 + i * 40, 25, 30, 4, new Color32(92, 102, 106, 255));
            }
            for (int i = 0; i < 2; i++) lanterns[i] = HangLantern(i == 0 ? 413 : 867);
            var sign = Frame(counter, "Sign", 640, 56, 370, 78).transform;
            Label(sign, "ShopHeading", "저 승   장 터", 185, 39, 330, 32, Gold, 62);
            shopRank = Label(counter, "MarketRank", "", 204, 69, 355, 19, paper);
            shopMoney = Label(counter, "Wallet", "", 1071, 69, 349, 24, Gold);

            for (int i = 0; i < 6; i++)
            {
                int index = i;
                var card = Frame(counter, "Ware" + i, ShelfX(i), ShelfY(i), 366, 128).transform;
                Box(card, "IconWell", 56, 64, 88, 94, new Color32(17, 47, 54, 255));
                wares[i] = Art(card, atlas, 56, 64, 76, 76);
                wareNames[i] = Label(card, "WareName" + i, "", 230, 20, 257, 18, Gold, 30);
                requirements[i] = Label(card, "Condition" + i, "", 231, 53, 263, 15, paper, 48);
                prices[i] = ButtonAt(card, "Buy" + i, "", 231, 101, 227, () => BuyWare(index));
            }
            for (int i = 0; i < 2; i++)
            {
                Box(counter, "Countertop", 640, 247 + i * 145, 1168, 11, new Color32(98, 53, 38, 255));
                Box(counter, "Polish", 640, 243 + i * 145, 1168, 3, new Color32(200, 135, 74, 255));
            }
            Frame(counter, "Bag", 640, 510, 1142, 106);
            Label(counter, "BagTitle", "◆    장착한 물품    ◆", 640, 427, 460, 19, Gold);
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                var slot = Frame(counter, "Worn" + i, BagX(i), 510, 174, 88);
                slot.raycastTarget = true;
                var inspect = slot.gameObject.AddComponent<Button>();
                inspect.navigation = new Navigation { mode = Navigation.Mode.None };
                inspect.onClick.AddListener(() => InspectEquipped(index));
                worn[i] = Art(slot.transform, atlas, 87, 29, 44, 44);
                belongings[i] = Label(slot.transform, "BagName" + i, "", 87, 65, 170, 14, paper, 30);
            }
            Box(counter, "OfferStrip", 640, 601, 1142, 46, Panel);
            shopHint = Label(counter, "MarketHint", "", 640, 601, 1120, 19, paper);
            leaveText = ButtonAt(counter, "Tomorrow", "이튿날 출근", 161, 664, 192, StartTomorrow);
            leaveText.color = Gold;
            ButtonAt(counter, "Forge", "대장간  ·  장비 강화", 399, 664, 250, OpenSmithy).color = Mint;
            refreshText = ButtonAt(counter, "Restock", "", 663, 664, 248, ChangeStock);
            ButtonAt(counter, "MarketBook", "물품 도감", 903, 664, 204, OpenCatalogue);
            ButtonAt(counter, "MarketTitle", "저장 후 타이틀", 1115, 664, 190, Exit);
            parcel = Art(counter, atlas, 0, 0, 70, 70);
            parcel.enabled = false;
            BuildMarketGuide();
            BuildRestock();
            BuildReplacement();
            BuildCatalogue();
        }

        private RectTransform HangLantern(int x)
        {
            var lamp = Place(counter, "Lantern", x, 27, 50, 87);
            lamp.pivot = new Vector2(.5f, 1);
            Art(lamp, halo, 25, 40, 148, 150).color = new Color32(255, 139, 49, 108);
            Box(lamp, "Cord", 25, 43, 4, 86, Gold);
            Box(lamp, "Rib", 25, 39, 27, 63, new Color32(102, 45, 32, 255));
            Box(lamp, "Paper", 25, 39, 40, 49, new Color32(219, 74, 42, 255));
            Box(lamp, "Fire", 25, 39, 24, 45, new Color32(255, 186, 77, 255));
            Box(lamp, "Core", 25, 39, 12, 38, new Color32(255, 224, 137, 255));
            for (int i = 0; i < 3; i++) Box(lamp, "Band", 25, 23 + 16 * i, 40, 2, new Color32(152, 57, 22, 186));
            return lamp;
        }

        private void BuildRestock()
        {
            restockPanel = Overlay("RestockPanel");
            var panel = Frame(restockPanel.transform, "ChangeShelf", 640, 360, 736, 348).transform;
            Label(panel, "ChangeHeading", "진열된 물품 6개를 전부 바꿀까요?", 368, 55, 686, 27, Gold);
            Label(panel, "ChangeNotice", "다른 물품 6개가 무작위로 진열됩니다. 구매는 별도입니다.\n장착한 물품은 그대로이며, 하루에 한 번만 바꿀 수 있습니다.",
                368, 132, 696, 19, paper, 82);
            restockBalance = Label(panel, "ChangeCost", "", 368, 211, 688, 21, Mint);
            ButtonAt(panel, "ConfirmRestock", "진열 바꾸기", 229, 285, 236, ConfirmRestock);
            ButtonAt(panel, "CancelRestock", "취소", 507, 285, 236, CancelRestock);
        }

        private void BuildReplacement()
        {
            replacement = Overlay("ReturnItem");
            var panel = Frame(replacement.transform, "Exchange", 640, 360, 892, 480).transform;
            Label(panel, "ExchangeTitle", "반납할 물품 선택", 446, 50, 830, 28, Gold);
            choosePrompt = Label(panel, "ExchangeCost", "", 446, 119, 840, 20, paper, 84);
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                swapLabels[i] = ButtonAt(panel, "Swap" + i, "", 235 + i % 2 * 422, 198 + i / 2 * 62, 398,
                    () => SelectReturn(index));
            }
            exchangeWarning = Label(panel, "ExchangeWarning", "", 446, 370, 829, 18, Gold);
            exchangeButton = ButtonAt(panel, "ConfirmExchange", "교체", 169, 428, 238, ConfirmExchange);
            ButtonAt(panel, "KeepGear", "취소", 723, 428, 238, CancelExchange);
        }

        private void BuildCatalogue()
        {
            catalogue = Overlay("ItemCatalogue");
            var panel = Frame(catalogue.transform, "Book", 640, 360, 1200, 638).transform;
            pageLabel = Label(panel, "BookPage", "", 600, 29, 1080, 24, Gold);
            Label(panel, "BonusRule", "품삯 보너스는 합산합니다.   ·   연쇄는 빈칸을 채운 뒤 방금 모은 넋의 조건을 다시 확인합니다. 최대 3회입니다.",
                600, 63, 1160, 17, paper);
            for (int i = 0; i < 12; i++)
            {
                var row = Box(panel, "Entry", 216 + i % 3 * 384, 138 + i / 3 * 111, 371, 100,
                    Pref.highContrast ? Color.black : new Color32(15, 41, 56, 255)).transform;
                entries[i] = Art(row, atlas, 42, 50, 60, 60);
                entriesTitle[i] = Label(row, "EntryTitle" + i, "", 218, 28, 290, 17, Gold);
                entriesRule[i] = Label(row, "EntryRule" + i, "", 218, 67, 294, 16, paper, 54);
            }
            ButtonAt(panel, "BookPrev", "이전 장", 237, 580, 268, () => FlipPage(-1));
            ButtonAt(panel, "BookNext", "다음 장", 600, 580, 268, () => FlipPage(1));
            ButtonAt(panel, "BookClose", "돌아가기", 963, 580, 268, CloseCatalogue);
        }
    }
}
