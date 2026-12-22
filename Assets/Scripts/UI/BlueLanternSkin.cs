using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    internal enum LanternPart
    {
        Panel, Tray, Card, Slot, Edge, Button, Main, Focus, Pressed, Disabled, Well, Check,
        Beam, Moon, Lamp, DimLamp, Wave, Coin, Spirit, Hook, Track, Knob, Tick, Nameplate
    }

    // 타이틀과 근무 화면이 한 장을 공유한다. 처음 만들 때만 도트를 찍고 이후에는 Sprite만 교체한다.
    internal sealed class BlueLanternSkin : IDisposable
    {
        private const int Cell = 32;
        private const int Width = Cell * 6;
        private const int Height = Cell * 4;
        private readonly Texture2D texture;
        private readonly Sprite[] sprites = new Sprite[24];
        private Color32[] pixels = new Color32[Width * Height];
        private int originX, originY;
        private readonly Color32 ink = Rgb(0x0e1020), bronze = Rgb(0x8c6455), brass = Rgb(0xcf965d);
        private readonly Color32 wood = Rgb(0x4d3436), grain = Rgb(0x77504a), brassLight = Rgb(0xf9cc85);
        private readonly Color32 jade = Rgb(0x85edcd), deepJade = Rgb(0x196069);
        private readonly Color32 black, panel, tray, card, edge, light;
        public bool Motion { get; set; }
        public bool HighContrast { get; }
        public Sprite this[LanternPart part] => sprites[(int)part];

        public BlueLanternSkin(bool highContrast)
        {
            HighContrast = highContrast;
            black = Color.black;
            panel = Surface(0x262739);
            tray = Surface(0x252436);
            card = Surface(0x393144);
            edge = highContrast ? Rgb(0xcadfe6) : bronze;
            light = highContrast ? Rgb(0xffffff) : brass;
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Blue Lantern", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            DrawFrames();
            DrawSymbols();
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            pixels = null;
        }

        private Color32 Surface(int rgb) => HighContrast ? black : Rgb(rgb);
        private static Color32 Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private void Begin(LanternPart part, int width, int height, int border = 0)
        {
            int index = (int)part;
            originX = index % 6 * Cell + 1;
            originY = index / 6 * Cell + 1;
            var rect = new Rect(originX, Height - originY - height, width, height);
            // 100 PPU 기준 도트 하나가 캔버스의 3픽셀이다. 모서리를 고정하고 가운데만 늘린다.
            var sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100f / 3, 0,
                SpriteMeshType.FullRect, Vector4.one * border);
            sprite.name = part.ToString();
            sprites[index] = sprite;
        }

        private void Paint(int x, int y, int w, int h, Color32 color)
        {
            for (int j = 0; j < h; j++)
            {
                int offset = (Height - 1 - originY - y - j) * Width + originX + x;
                for (int i = 0; i < w; i++) pixels[offset + i] = color;
            }
        }

        private void Cut(int x, int y, int w, int h, Color32 color)
        {
            Paint(x + 1, y, w - 2, h, color);
            Paint(x, y + 1, w, h - 2, color);
        }

        private void Plate(LanternPart part, Color32 face, Color32 rim, Color32 line, bool rivets = true)
        {
            Begin(part, 21, 21, 7);
            Cut(0, 0, 21, 21, ink);
            Cut(1, 1, 19, 18, rim);
            Cut(2, 2, 17, 16, face);
            Paint(4, 1, 13, 1, line);
            if (!rivets) return;
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 2 : 17;
                for (int j = 0; j < 2; j++)
                {
                    int y = j == 0 ? 2 : 15;
                    Paint(x, y, 2, 2, bronze);
                    Paint(x, y, 1, 1, brassLight);
                }
            }
        }

        private void Key(LanternPart part, Color32 face, Color32 rim, Color32 top, bool pressed = false)
        {
            Begin(part, 17, 13, 5);
            int y = pressed ? 1 : 0;
            Cut(0, y, 17, 13 - y, ink);
            Cut(0, y, 17, 12, rim);
            Cut(1, 1 + y, 15, 10, face);
            Paint(3, y + 1, 11, 1, top);
            Paint(3, y + 10, 11, 1, tray);
            if (part != LanternPart.Focus && !pressed) return;
            for (int side = 0; side < 2; side++)
                Paint(side == 0 ? 1 : 15, y + 5, 1, 2, jade);
        }

        private void DrawFrames()
        {
            Plate(LanternPart.Panel, panel, edge, brass);
            Plate(LanternPart.Tray, tray, edge, light);
            Plate(LanternPart.Card, card, ink, light);
            Plate(LanternPart.Slot, Surface(0x2f3042), edge, light, false);
            Plate(LanternPart.Well, Surface(0x191b2c), ink, bronze, false);
            Plate(LanternPart.Nameplate, Surface(0x30384b), edge, light);
            Begin(LanternPart.Edge, 11, 11, 4);
            Cut(0, 0, 11, 11, Color.white);
            Paint(1, 1, 9, 9, Color.clear);
            Key(LanternPart.Button, Surface(0x374055), HighContrast ? light : ink, Rgb(0x69748c));
            Key(LanternPart.Main, Surface(0x235663), HighContrast ? light : ink, Rgb(0x538d94));
            Key(LanternPart.Focus, Rgb(0x205e5e), jade, jade);
            Key(LanternPart.Pressed, Rgb(0x123740), brassLight, deepJade, true);
            Key(LanternPart.Disabled, Surface(0x292b39), ink, Rgb(0x42475c));
            Begin(LanternPart.Check, 9, 9, 3);
            Cut(0, 0, 9, 9, light);
            Paint(1, 1, 7, 7, ink);
            Begin(LanternPart.Track, 9, 7, 3);
            Cut(0, 0, 9, 7, edge);
            Cut(1, 1, 7, 5, ink);
            Begin(LanternPart.Knob, 7, 11, 3);
            Cut(0, 0, 7, 11, ink);
            Cut(1, 1, 5, 9, light);
            Paint(2, 2, 3, 2, brassLight);
            Paint(3, 4, 1, 4, wood);
            Begin(LanternPart.Beam, 29, 11, 5);
            Cut(0, 0, 29, 11, ink);
            Cut(1, 1, 27, 8, wood);
            Paint(2, 1, 25, 1, light);
            Paint(2, 5, 1, 1, grain);
            Paint(26, 5, 1, 1, grain);
            foreach (int x in new[] { 3, 24 })
            {
                Paint(x, 1, 2, 8, brass);
                Paint(x, 2, 2, 1, brassLight);
            }
        }

        private void Glyph(LanternPart part, string[] rows, Color32 a, Color32 b, Color32 c, Color32 d)
        {
            Begin(part, rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char pixel = rows[y][x];
                    if (pixel == '.') continue;
                    Paint(x, y, 1, 1, pixel switch { '#' => ink, 'a' => a, 'b' => b, 'c' => c, _ => d });
                }
            }
        }

        private void DrawSymbols()
        {
            string[] lamp =
            {
                ".....##.....",".....##.....","..########..","..#aaaaaa#..",".##bbbbbb##.",
                "#abccccccba#","#abcddddcba#","#abcddddcba#","#abccccccba#",".##bbbbbb##.",
                "..#aaaaaa#..","..########..","....#bb#....","....#bb#....","....b..b...."
            };
            Glyph(LanternPart.Lamp, lamp, bronze, deepJade, Rgb(0x55ac99), jade);
            Glyph(LanternPart.DimLamp, lamp, bronze, deepJade, Rgb(0x428a83), Rgb(0x65d6bd));
            Glyph(LanternPart.Moon, new[] { "...aa.....","..aa......",".aa.......","aaa.......",
                "aaa......a","aaaa....aa",".aaaaaaaa.","..aaaaaa..","....aa...." }, brassLight, ink, ink, ink);
            Glyph(LanternPart.Wave, new[] { "...........aa.......","..........a..a......","....aaa..a....aaa...",
                "...a...aa..bb....a..","..a..b....b..b....a.","aa..bbbaaa....aa...a","..aa.......aa...aaa.",
                "aaaaa....aaaaaa....." }, Rgb(0x574657), edge, ink, ink);
            Glyph(LanternPart.Hook, new[] { "aaa","bbb","bbb","bbb" }, brassLight, brass, ink, ink);
            Glyph(LanternPart.Coin, new[] { "..####..",".#aaaa#.","#abbbbc#","#ab##bc#","#ab##bc#",
                "#abbbbc#",".#cccc#.","..####.." }, brassLight, Rgb(0xf7a440), bronze, ink);
            Glyph(LanternPart.Spirit, new[] { "..aaaa..",".abbbba.","abccccba","abcbbcba","abcbcbba",
                ".abbbba.","...aba..","..aa....",".a......" }, deepJade, jade, Color.white, ink);
            Glyph(LanternPart.Tick, new[] { "....a","...a.","a.a..",".a..." }, Color.white, ink, ink, ink);
        }

        public void Dress(Image image, LanternPart part)
        {
            image.color = Color.white;
            image.sprite = this[part];
            image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        }

        public void Bind(Button button, Image image, LanternPart part = LanternPart.Button)
        {
            Dress(image, part);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = this[LanternPart.Focus],
                selectedSprite = this[LanternPart.Focus],
                pressedSprite = this[LanternPart.Pressed],
                disabledSprite = this[LanternPart.Disabled]
            };
        }

        // 장식은 레이캐스트를 받지 않는다. 고정 위치와 늘어나는 창의 가장자리를 별도로 지정한다.
        public Image Add(Transform parent, LanternPart part, float x, float y, float w, float h, float anchorX = 0, float anchorY = 1)
        {
            var image = new GameObject(part.ToString(), typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(anchorX, anchorY);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            image.raycastTarget = false;
            Dress(image, part);
            if (part == LanternPart.Lamp) image.gameObject.AddComponent<LanternLight>().Setup(this, image);
            return image;
        }

        public void HangLanterns(RectTransform page, bool waves = true)
        {
            Add(page, LanternPart.Beam, 0, 6, page.sizeDelta.x + 24, 30, .5f);
            Add(page, LanternPart.Moon, 0, 5, 20, 18, .5f);
            for (int i = 0; i < 2; i++)
            {
                float offset = i == 0 ? 9 : -9;
                var cord = Add(page, LanternPart.Hook, offset, 29, 3, 24, i);
                cord.color = new Color32(118, 91, 93, 255);
                Add(page, LanternPart.Lamp, offset, 63, 48, 60, i);
                if (!waves) continue;
                var wave = Add(page, LanternPart.Wave, i == 0 ? 60 : -60, -42, 60, 24, i, 0);
                if (i == 1) wave.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
        }

        public void Hooks(Transform parent)
        {
            Add(parent, LanternPart.Hook, 20, 1, 9, 12);
            Add(parent, LanternPart.Hook, -20, 1, 9, 12, 1);
        }

        public void Dispose()
        {
            foreach (var sprite in sprites) if (sprite != null) UnityEngine.Object.Destroy(sprite);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
