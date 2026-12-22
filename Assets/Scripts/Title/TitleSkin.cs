using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class TitleController
    {
        private BlueLanternSkin normalSkin, contrastSkin, skin;
        private Image letterPanel, guidance, skipHint;

        private void ApplyLanternSkin(bool highContrast, bool motion)
        {
            var next = highContrast ? (contrastSkin ??= new BlueLanternSkin(true)) : (normalSkin ??= new BlueLanternSkin(false));
            if (normalSkin != null) normalSkin.Motion = motion;
            if (contrastSkin != null) contrastSkin.Motion = motion;
            if (skin == next) return;
            skin = next;

            if (letterPanel == null) BuildLetterPanel();
            skin.Dress(letterPanel, LanternPart.Panel);
            skin.Dress(guidance, LanternPart.Tray);
            skin.Dress(skipHint, LanternPart.Nameplate);
            foreach (var button in buttons) button.ApplySkin(skin);
            foreach (var slider in sliders)
            {
                skin.Dress(slider.transform.Find("Channel").GetComponent<Image>(), LanternPart.Track);
                skin.Dress(slider.handleRect.GetComponent<Image>(), LanternPart.Knob);
                slider.fillRect.GetComponent<Image>().color = new Color32(114, 222, 195, 255);
                skin.Dress(slider.transform.parent.Find("Highlight").GetComponent<Image>(), LanternPart.Main);
            }
        }

        private void BuildLetterPanel()
        {
            var root = (RectTransform)body.transform.parent;
            foreach (Transform child in root)
            {
                if (child.name is "Shadow" or "Sides" or "Gold border" or "Ink" or "Header" or "Facet")
                    child.gameObject.SetActive(false);
            }
            letterPanel = root.gameObject.AddComponent<Image>();
            letterPanel.raycastTarget = true;
            skin.HangLanterns(root);
            guidance = hint.transform.parent.GetComponent<Image>();
            skipHint = arrival.transform.Find("Skip hint").GetComponent<Image>();
            var lamp = firstVoyage.transform.Find("Lantern");
            if (lamp != null)
            {
                lamp.gameObject.SetActive(false);
                skin.Add(firstVoyage.transform, LanternPart.Lamp, 34, 27, 32, 40);
            }
        }

        private void OnDestroy()
        {
            normalSkin?.Dispose();
            contrastSkin?.Dispose();
        }
    }
}
