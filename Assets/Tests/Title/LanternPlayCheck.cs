#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace AfterRiver.Tests
{
    public sealed partial class TitlePlayCheck
    {
        private IEnumerator CheckLanternUI()
        {
            var title = GameObject.Find("Depart").GetComponent<Image>();
            var atlas = title.sprite.texture;
            Check(atlas.filterMode == FilterMode.Point && atlas.mipmapCount == 1, "Pixel atlas");
            Check(title.type == Image.Type.Sliced && title.sprite.border.x > 0, "Title slice");
            yield return Click("Depart");
            yield return new WaitForSecondsRealtime(3.45f);
            var panel = GameObject.Find("DialoguePanel").GetComponent<Image>();
            Check(panel.raycastTarget && panel.sprite.texture == atlas, "Whole dialogue accepts input");
            var next = GameObject.Find("BeginShift").GetComponent<Button>();
            var image = (Image)next.targetGraphic;
            var rect = image.rectTransform;
            var size = rect.rect.size;
            yield return Hover("BeginShift");
            Check(image.overrideSprite == next.spriteState.highlightedSprite, "Focus sprite");
            yield return Capture("OfficerFocus");
            var pointer = new MouseState { position = rect.TransformPoint(rect.rect.center) };
            InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            Check(image.overrideSprite == next.spriteState.pressedSprite && rect.rect.size == size, "Press without resize");
            InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left, false));
            yield return null;
            yield return null;
            Check(Read("Dialogue").Contains("보이느냐"), "First line revealed");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Click("ShiftPause");
            yield return Capture("Pause");
            yield return Click("ResumeRiver");
            yield return Click("ShiftBook");
            yield return Capture("SoulBook");
            yield return Click("TaleEntry0");
            yield return Capture("FirstTale");
            yield return Click("TaleClose");
            yield return Click("Dismiss");
            yield return Click("ShiftHelp");
            yield return Capture("Help");
            yield return Click("Dismiss");
            Check(ReadShift().actionId == 0 && ReadShift().dailyStoryRead, "Reading did not consume a haul");
            foreach (var part in GameObject.Find("FirstShift").GetComponentsInChildren<Image>(true))
            {
                if (part.sprite == null || part.sprite.texture != atlas) continue;
                if (part.sprite.name is "Lamp" or "DimLamp" or "Wave" or "Beam" or "Moon" or "Hook")
                    Check(!part.raycastTarget, "Decoration blocks pointer " + part.name);
            }
        }
    }
}
#endif
