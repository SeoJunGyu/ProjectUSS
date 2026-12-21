using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed class TitleContrast : MonoBehaviour
    {
        [SerializeField] private Graphic[] surfaces;
        [SerializeField] private Graphic[] lettering;
        private Color[] originalSurfaces;
        private Color[] originalText;
        private bool active;

        private void Awake()
        {
            originalSurfaces = System.Array.ConvertAll(surfaces, item => item.color);
            originalText = System.Array.ConvertAll(lettering, item => item.color);
        }

        public void SetContrast(bool highContrast)
        {
            if (active == highContrast)
            {
                return;
            }

            active = highContrast;
            for (int i = 0; i < surfaces.Length; i++)
            {
                surfaces[i].color = active ? Color.black : originalSurfaces[i];
            }

            for (int i = 0; i < lettering.Length; i++)
            {
                lettering[i].color = active ? Color.white : originalText[i];
            }
        }
    }
}
