using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class LanternLight : MonoBehaviour
    {
        private BlueLanternSkin skin;
        private Image target;
        private bool dim;

        internal void Setup(BlueLanternSkin source, Image image)
        {
            skin = source;
            target = image;
        }

        private void Update()
        {
            bool next = skin.Motion && (int)(Time.unscaledTime / .55f) % 2 == 1;
            if (dim == next) return;
            dim = next;
            target.sprite = skin[dim ? LanternPart.DimLamp : LanternPart.Lamp];
        }
    }
}
