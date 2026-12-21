using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    // 글자 뒤만 어둡게 하고 사공과 강의 반사광은 보존한다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TitleShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            AddRow(mesh, rect, 0, 0);
            AddRow(mesh, rect, 0.13f, 0.91f);
            AddRow(mesh, rect, 1, 0.91f);
        }

        private void AddRow(VertexHelper mesh, Rect rect, float depth, float opacity)
        {
            int start = mesh.currentVertCount;
            Color tint = color;
            tint.a *= opacity;
            float y = rect.yMax - depth * rect.height;
            mesh.AddVert(new Vector3(rect.xMin, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin + rect.width * 0.6f, y), tint, Vector2.zero);
            tint.a = 0;
            mesh.AddVert(new Vector3(rect.xMax, y), tint, Vector2.zero);
            if (start == 0)
            {
                return;
            }

            for (int i = start; i < start + 2; i++)
            {
                mesh.AddTriangle(i - 3, i - 2, i);
                mesh.AddTriangle(i, i - 2, i + 1);
            }
        }
    }
}
