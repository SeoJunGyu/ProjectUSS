using UnityEngine;

namespace AfterRiver.Presentation
{
    // 16:9 구도와 UI의 기준점을 함께 유지한다. 화면 바깥은 검은 띠로 가린다.
    public sealed class TitleViewport : MonoBehaviour
    {
        [SerializeField] private Camera riverCamera;
        [SerializeField] private RectTransform content;
        [SerializeField] private RectTransform[] borders;
        private int width;
        private int height;

        private void OnEnable()
        {
            Resize();
        }

        private void Update()
        {
            if (width == Screen.width && height == Screen.height)
            {
                return;
            }

            Resize();
        }

        private void Resize()
        {
            width = Mathf.Max(1, Screen.width);
            height = Mathf.Max(1, Screen.height);
            float scale = Mathf.Min(width / 1280f, height / 720f);
            content.localScale = new Vector3(scale, scale, 1);
            riverCamera.orthographicSize = 3.6f * height / (720f * scale);
            float padX = Mathf.Max(0, (width - 1280 * scale) * 0.5f);
            float padY = Mathf.Max(0, (height - 720 * scale) * 0.5f);
            borders[0].sizeDelta = borders[1].sizeDelta = new Vector2(width, padY);
            borders[2].sizeDelta = borders[3].sizeDelta = new Vector2(padX, height);
        }
    }
}
