using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private Texture2D echoAtlas;
        private GameObject talePage;
        private Text taleHeading, taleBody, taleRule;
        private RawImage taleSpirit;

        private void BuildCharmAtlas()
        {
            // 12칸 도안을 두 배로 찍어 기존 24px 물품과 픽셀 크기를 맞춘다.
            var rows = Resources.Load<TextAsset>("FirstShift/ChainIcons").text.Trim().Split('\n');
            int width = (data.charms.Length - 24) * 24;
            echoAtlas = new Texture2D(width, 24, TextureFormat.RGBA32, false)
                { name = "EchoAtlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var sheet = new Color32[width * 24];
            Color[] accents = { Mint, Danger, Gold, new Color32(129, 187, 255, 255), Mint, new Color32(180, 142, 255, 255) };
            for (int j = 0; j < data.charms.Length - 24; j++)
            {
                Color tint = j < 6 ? accents[j] : MarkTint(j - 6);
                for (int y = 0; y < 24; y++)
                for (int x = 0; x < 24; x++)
                {
                    char p = rows[j][y / 2 * 12 + x / 2];
                    sheet[(23 - y) * width + 24 * j + x] = p switch
                    {
                        'w' => paper,
                        'g' => Gold,
                        'd' => Danger,
                        'a' => Color.Lerp(tint, ink, .44f),
                        'k' => tint,
                        _ => Color.clear
                    };
                }
            }
            echoAtlas.SetPixels32(sheet);
            echoAtlas.Apply(false, true);
        }

        private void ShowCharm(RawImage icon, FerryTable.Charm item)
        {
            bool extra = item.row >= 3;
            int index = (item.row - 3) * 12 + item.col;
            icon.texture = extra ? echoAtlas : atlas;
            icon.uvRect = extra ? new Rect((index * 24 + .4f) / echoAtlas.width, 0, 23.2f / echoAtlas.width, 1) : Cell(item.col, item.row);
        }

        private void BuildTales()
        {
            Label(icons.transform, "ReadTale", "넋을 눌러 사연을 읽어 보세요", 640, 531, 600, 16, Mint);
            talePage = Box(popup.transform, "Tale", 640, 360, 1280, 720, new Color32(1, 7, 19, 232)).gameObject;
            talePage.GetComponent<Image>().raycastTarget = true;
            var page = Window(talePage.transform, "Register", 640, 360, 886, 528).transform;
            Art(page, halo, 443, 86, 240, 182).color = new Color(.21f, .67f, .66f, .7f);
            taleSpirit = Art(page, atlas, 443, 83, 108, 108);
            taleHeading = Label(page, "TaleName", "", 443, 166, 860, 28, Gold);
            Box(page, "Rule", 443, 207, 740, 2, new Color32(149, 101, 46, 255));
            taleBody = Label(page, "TaleBody", "", 443, 293, 828, 21, paper, 165);
            taleBody.lineSpacing = 1.5f;
            taleRule = Label(page, "TaleFee", "", 443, 408, 822, 19, Mint);
            ButtonAt(page, "TaleClose", "도감으로", 443, 473, 224, CloseTale);
            talePage.SetActive(false);
        }

        private void ReadTale(int id)
        {
            var soul = data.spirits[id];
            if (!preview && day < soul.firstDay) return;
            taleHeading.text = soul.name + (state.HasLights ? "   ·   " + Lights.Name(id) + "빛" : "") + "   ·   " + soul.symbol;
            taleBody.text = soul.tale;
            taleRule.text = $"기본 {soul.@base}닢   /   {soul.rule}";
            taleSpirit.uvRect = Cell(id, 0);
            talePage.transform.SetAsLastSibling();
            talePage.SetActive(true);
            Play(drops[id % 4], .29f);
        }

        private void CloseTale()
        {
            talePage.SetActive(false);
            inputFrame = Time.frameCount;
        }
    }
}
