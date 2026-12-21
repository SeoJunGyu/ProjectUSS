using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    // 고정 배경 위에 수면 반짝임과 부유물을 한 장의 UI 메시로 그린다.
    public sealed class PracticeWater : MaskableGraphic
    {
        private int tick;

        public void Animate(float time)
        {
            int frame = Mathf.FloorToInt(time * 10);
            if (tick == frame)
            {
                return;
            }
            tick = frame;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < 28; i++)
            {
                int phase = (tick + i * 19) % 32;
                float wave = Mathf.Sin(phase * Mathf.PI / 32);
                int x = (i * 197 + 2 * phase) % 1240;
                int y = 186 + 2 * (i * 7 % 10);
                AddGlint(mesh, x, y, 4 + 2 * Mathf.RoundToInt(wave * 13), (byte)(wave * 117));
            }
            for (int i = 0; i < 48; i++)
            {
                int y = (i * 43 + tick) % 172;
                int x = (i * 311 + Mathf.RoundToInt(5 * Mathf.Sin(y * 0.07f))) % 1276;
                AddGlint(mesh, x, 546 - 2 * y, i % 3 == 0 ? 4 : 2, (byte)(Mathf.Sin(y * Mathf.PI / 172) * 98));
            }
        }

        private static void AddGlint(VertexHelper mesh, int x, int y, int width, byte opacity)
        {
            var tint = new Color32(140, 252, 255, opacity);
            int index = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, -y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, -y - 2), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + width, -y - 2), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + width, -y), tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
