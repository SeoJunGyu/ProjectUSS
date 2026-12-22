#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using System.IO;
using AfterRiver.Presentation;
using AfterRiver.Saves;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace AfterRiver.Tests
{
    // 검사용 개발 빌드에서만 -checkTitle 인자로 실행한다.
    public sealed partial class TitlePlayCheck : MonoBehaviour
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private int failures;
        private string output;
        private string Selection => EventSystem.current.currentSelectedGameObject?.name;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RunChecks()
        {
            if (Debug.isDebugBuild && !Application.isEditor &&
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-checkTitle") >= 0)
            {
                new GameObject("TitlePlayCheck").AddComponent<TitlePlayCheck>();
            }
        }

        private void Check(bool result, string name)
        {
            if (!result)
            {
                failures++;
                Debug.LogError($"[Title] {name} selection={Selection}");
            }
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private void CheckHint(string expected)
        {
            var hint = GameObject.Find("Message").GetComponent<Text>();
            Check(hint.text.Contains(expected), "Hint " + expected + " => " + hint.text);
            Check(hint.preferredWidth <= hint.rectTransform.rect.width + 2, "Hint width " + hint.text);
            foreach (char glyph in hint.text)
            {
                Check(char.IsWhiteSpace(glyph) || hint.font.HasCharacter(glyph), "Hint glyph " + glyph);
            }
        }

        private IEnumerator Hover(string name)
        {
            var rect = GameObject.Find(name).GetComponent<RectTransform>();
            var point = new MouseState { position = rect.TransformPoint(rect.rect.center) };
            InputSystem.QueueStateEvent(mouse, point);
            yield return null;
            yield return null;
        }

        private IEnumerator Click(string name)
        {
            var target = GameObject.Find(name);
            if (target == null)
            {
                Debug.LogError("[Title] Missing target " + name);
                Application.Quit(2);
                yield break;
            }
            var rect = target.GetComponent<RectTransform>();
            var position = (Vector2)rect.TransformPoint(rect.rect.center);
            var point = new MouseState { position = position };
            InputSystem.QueueStateEvent(mouse, point);
            yield return null;
            InputSystem.QueueStateEvent(mouse, point.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, point.WithButton(MouseButton.Left, false));
            yield return null;
            yield return null;
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(0.2f);
            yield return new WaitForEndOfFrame();
            foreach (Text text in FindObjectsByType<Text>())
            {
                foreach (char glyph in text.text)
                {
                    if (!char.IsWhiteSpace(glyph))
                    {
                        Check(text.font.HasCharacter(glyph), "Missing glyph " + glyph);
                    }
                }

                Check(text.preferredWidth <= text.rectTransform.rect.width + 2, "Width " + text.text);
            }

            // 숨겨진 테스트 창의 스왑 체인은 비어 있을 수 있어 같은 크기의 RT로 캡처한다.
            var root = FindAnyObjectByType<TitleController>().GetComponent<Canvas>();
            var cam = Camera.main;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var previous = RenderTexture.active;
            cam.targetTexture = target;
            root.renderMode = RenderMode.ScreenSpaceCamera;
            root.worldCamera = cam;
            root.planeDistance = 1;
            root.sortingOrder = 200;
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            cam.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            root.worldCamera = null;
            root.renderMode = RenderMode.ScreenSpaceOverlay;
            root.sortingOrder = 0;
            RenderTexture.ReleaseTemporary(target);
            string file = $"{name}-{image.width}x{image.height}.png";
            File.WriteAllBytes(Path.Combine(output, file), image.EncodeToPNG());
            Destroy(image);
            Debug.Log("[Title] " + file);
        }

        private IEnumerator Watchdog()
        {
            bool profiling = System.Array.Exists(System.Environment.GetCommandLineArgs(), x => x.StartsWith("weekPerf") || x == "weekRun");
            yield return new WaitForSecondsRealtime(profiling ? 210 : 110);
            Debug.LogError("[Title] Timed out");
            Application.Quit(3);
        }

        private void CheckMix(float master, float music, float effects)
        {
            var opening = FindAnyObjectByType<HarborOpening>();
            var ui = FindAnyObjectByType<TitleController>().GetComponent<AudioSource>();
            var mixer = ui.outputAudioMixerGroup.audioMixer;
            Check(ui.outputAudioMixerGroup.name == "SFX" && ui.mute == (master * effects == 0), "UI routing");
            foreach (AudioSource source in opening.GetComponents<AudioSource>())
            {
                var group = source.outputAudioMixerGroup;
                bool score = source.clip.name is "HarborSong" or "CrossingSong" or "Judgment" or "MarketSong";
                Check(group.audioMixer == mixer && group.name == (score ? "BGM" : "SFX"), source.clip.name);
                Check(source.mute == (master * (score ? music : effects) == 0), "Mute " + source.clip.name);
                if (source.loop && source.volume > 0 && AudioSettings.dspTime > 0.3)
                {
                    Check(source.isPlaying, "Stopped loop " + source.clip.name);
                }
            }

            CheckGain(mixer, "MasterVolume", master);
            CheckGain(mixer, "BGMVolume", music);
            CheckGain(mixer, "SFXVolume", effects);
        }

        private void CheckGain(UnityEngine.Audio.AudioMixer mixer, string name, float expected)
        {
            Check(mixer.GetFloat(name, out float db), name);
            float actual = db <= -80f ? 0 : Mathf.Pow(10, db / 20f);
            Check(Mathf.Abs(actual - expected) < 0.001f, name + " decibels " + db);
        }

        private IEnumerator CheckListener()
        {
            var master = GameObject.Find("Master").GetComponent<TitleVolumeSlider>();
            var music = GameObject.Find("Music").GetComponent<TitleVolumeSlider>();
            var effects = GameObject.Find("Effects").GetComponent<TitleVolumeSlider>();
            var ui = FindAnyObjectByType<TitleController>().GetComponent<AudioSource>();
            var opening = FindAnyObjectByType<HarborOpening>();
            AudioClip sample = null;
            foreach (var source in opening.GetComponents<AudioSource>())
            {
                if (!source.loop)
                {
                    sample = source.clip;
                }
            }

            var data = new float[4096];
            AudioListener.GetOutputData(data, 0);
            AudioListener.GetOutputData(data, 1);
            master.value = 11;
            yield return CheckPeak(data, "Background", true);
            music.value = 0;
            CheckMix(0.55f, 0, 1);
            yield return CheckPeak(data, "Wind only", true);
            ui.PlayOneShot(sample, 0.3f);
            yield return CheckPeak(data, "SFX only", true);
            effects.value = 0;
            yield return CheckPeak(data, "SFX off", false);
            music.value = 20;
            yield return CheckPeak(data, "Music only", true);
            master.value = 0;
            effects.value = 20;
            yield return CheckPeak(data, "Master off", false);
            ui.Stop();
            master.value = 16;
        }

        private IEnumerator CheckPeak(float[] samples, string label, bool audible)
        {
            yield return new WaitForSecondsRealtime(0.32f);
            float peak = 0;
            for (int pass = 0; pass < 6; pass++)
            {
                for (int channel = 0; channel < 2; channel++)
                {
                    AudioListener.GetOutputData(samples, channel);
                    foreach (float value in samples)
                    {
                        peak = Mathf.Max(peak, Mathf.Abs(value));
                    }
                }
                yield return null;
            }

            Debug.Log($"[Title] {label} peak={peak}");
            Check(audible ? peak > 0.0001f : peak == 0, label);
        }


        private void CheckSavedSettings()
        {
            var settings = FindAnyObjectByType<TitleController>().Settings;
            Check(settings.master == 35 && settings.music == 50 && settings.effects == 50, "Saved gains");
            Check(settings.highContrast && !settings.transitions && settings.reduceMotion, "Display toggles");
            Check(!settings.rightClickRecover && !settings.numberKeys && !settings.enterConfirm, "Input toggles");
            Check(settings.lastTab == 1, "Tab");
            Check(settings.colorVision == ColorVisionMode.Deutan && UiTheme.Mode == settings.colorVision, "Saved palette");
            Check(!GameObject.Find("Continue").GetComponent<TitleButton>().interactable, "Settings only");
        }

        private void CheckPreview(ColorVisionMode mode)
        {
            Check(UiTheme.Mode == mode, "Mode " + mode);
            Check(GameObject.Find("Mode marker " + (int)mode) != null, "Selection marker");
            var names = new[] { "안전", "위험", "선택", "사용 불가" };
            var symbols = new System.Collections.Generic.HashSet<Sprite>();
            for (int i = 0; i < names.Length; i++)
            {
                var role = (UiRole)i;
                var badge = GameObject.Find("Badge" + role).transform;
                var icon = badge.Find("Symbol").GetComponent<Image>();
                var text = badge.Find("Caption").GetComponent<Text>();
                Check(icon.sprite != null && symbols.Add(icon.sprite), "Unique symbol " + role);
                Check(text.text == names[i] && text.color == icon.color, "Status caption " + role);
                Check(icon.color == UiTheme.Get(role, Color.clear), "Palette " + role);
            }
        }

        private IEnumerator CheckColorModes()
        {
            yield return Click("DisplayTab");
            yield return Press(Key.DownArrow);
            yield return Press(Key.DownArrow);
            Check(Selection == "ColorPicker", "Display color picker");
            CheckHint("색각 보정");
            yield return Press(Key.Enter);
            CheckPreview(ColorVisionMode.Standard);
            yield return Capture("Standard");
            Check(Selection == "Standard", "Current mode focus");
            yield return Press(Key.RightArrow);
            Check(Selection == "Protan" && UiTheme.Mode == ColorVisionMode.Standard, "Focus before submit");
            yield return Press(Key.Enter);
            CheckPreview(ColorVisionMode.Protan);
            CheckHint("노란색");
            yield return Capture("Protan");
            yield return Click("Tritan");
            CheckPreview(ColorVisionMode.Tritan);
            CheckHint("분홍색");
            yield return Capture("Tritan");
            yield return Click("Deutan");
            CheckPreview(ColorVisionMode.Deutan);
            CheckHint("주황색");
            yield return Capture("Deutan");
            yield return Press(Key.DownArrow);
            Check(Selection == "Accept", "Confirm preview");
            yield return Press(Key.Enter);
            Check(Selection == "ColorPicker" && UiTheme.Mode == ColorVisionMode.Deutan, "Return to display");
            Check(GameObject.Find("ColorPicker").GetComponentInChildren<Text>().text.Contains("녹색약"), "Mode in row");
            Check(!FindAnyObjectByType<TitleController>().Settings.highContrast, "No automatic apply");
            yield return Capture("DisplayColor");
            yield return Click("ColorPicker");
            Check(Selection == "Deutan", "Restore selected mode");
            yield return Click("Protan");
            yield return Click("Back");
            Check(Selection == "ColorPicker" && UiTheme.Mode == ColorVisionMode.Deutan, "Cancel preview only");
        }

        private IEnumerator VerifyRestart()
        {
            Check(Selection == "Depart", "Skip intro in reduced motion");
            CheckSavedSettings();
            CheckMix(0.35f, 0.5f, 0.5f);
            yield return Click("Settings");
            Check(Selection == "AudioTab", "Restored selection");
            Check(GameObject.Find("Master").GetComponent<TitleVolumeSlider>().Level == 35, "Restored volume");
            yield return Capture("Restored");
            yield return Click("DisplayTab");
            yield return Click("ColorPicker");
            CheckPreview(ColorVisionMode.Deutan);
            yield return Click("Standard");
            CheckPreview(ColorVisionMode.Standard);
            yield return Press(Key.Escape);
            Check(Selection == "ColorPicker" && UiTheme.Mode == ColorVisionMode.Deutan, "Esc preview");
            yield return Press(Key.Escape);
            CheckSavedSettings();
            yield return Click("Storage");
            yield return Capture("Saved");
            Debug.Log($"[Title] restarted failures={failures}");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            output = Path.Combine(Application.dataPath, "..", "Checks");
            Directory.CreateDirectory(output);
            StartCoroutine(Watchdog());
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            yield return new WaitForSecondsRealtime(0.5f);
            var args = System.Environment.GetCommandLineArgs();
            int shift = System.Array.IndexOf(args, "-checkShift");
            if (shift >= 0 && shift + 1 < args.Length)
            {
                yield return CheckShift(args[shift + 1]);
                yield break;
            }
            int stage = System.Array.IndexOf(args, "-checkVoyage");
            if (stage >= 0 && stage + 1 < args.Length)
            {
                yield return CheckVoyage(args[stage + 1]);
                yield break;
            }

            if (System.Array.IndexOf(args, "-verifySettings") >= 0)
            {
                yield return VerifyRestart();
                yield break;
            }

            Check(Selection == "Skip", "Intro");
            yield return Capture("Arrival");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-checkSkip") >= 0)
            {
                yield return Press(Key.Enter);
                Check(Selection == "Depart" && GameObject.Find("Modal") == null, "Skip only");
            }
            else
            {
                yield return new WaitForSecondsRealtime(6);
            }

            yield return new WaitForSecondsRealtime(0.5f);
            Check(Selection == "Depart", "First choice");
            Check(!GameObject.Find("Continue").GetComponent<TitleButton>().interactable, "No save");
            yield return Capture("Title");
            yield return Press(Key.DownArrow);
            Check(Selection == "Storage", "Storage follows departure");
            yield return Press(Key.Enter);
            Check(Selection == "Back", "Keyboard submit");
            yield return Capture("StorageKeyboard");
            yield return Press(Key.Escape);
            Check(Selection == "Storage", "Focus restore");
            yield return Click("Settings");
            Check(Selection == "DisplayTab", "Open settings");
            Check(GameObject.Find("ColorTab") == null, "No separate color tab");
            var top = GameObject.Find("Contrast").GetComponent<RectTransform>();
            var next = GameObject.Find("ColorPicker").GetComponent<RectTransform>();
            Check(top.anchoredPosition.y - next.anchoredPosition.y - top.rect.height >= 16, "Display button gap");
            yield return Capture("Display");
            yield return Click("ColorPicker");
            yield return Click("Protan");
            CheckPreview(ColorVisionMode.Protan);
            yield return Capture("Preview");
            var badge = GameObject.Find("BadgeSafe").GetComponent<UiStatusBadge>();
            badge.gameObject.SetActive(false);
            badge.SetStatus(UiRole.Danger);
            yield return Click("Standard");
            badge.gameObject.SetActive(true);
            Check(badge.GetComponentInChildren<Text>().text == "위험" &&
                badge.GetComponentInChildren<Text>().color == UiTheme.Get(UiRole.Danger, Color.clear), "Reuse badge");
            badge.SetStatus(UiRole.Safe);
            CheckPreview(ColorVisionMode.Standard);
            yield return Click("Accept");
            yield return Click("DisplayTab");
            yield return Press(Key.DownArrow);
            Check(Selection == "Contrast", "Display first row");
            CheckHint("흰색");
            yield return Press(Key.UpArrow);
            Check(Selection == "DisplayTab", "Back to active tab");
            yield return Click("AudioTab");
            yield return Press(Key.DownArrow);
            Check(Selection == "Master", "Audio keyboard");
            Check(GameObject.Find("Accept").transform.position.x < GameObject.Find("Back").transform.position.x, "Apply left");
            CheckMix(0.8f, 1, 1);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noaudio") < 0)
            {
                yield return CheckListener();
            }
            yield return Press(Key.LeftArrow);
            CheckMix(0.75f, 1, 1);
            yield return Press(Key.DownArrow);
            Check(Selection == "Music", "Focus music");
            yield return Press(Key.LeftArrow);
            CheckMix(0.75f, 0.95f, 1);
            yield return Press(Key.DownArrow);
            Check(Selection == "Effects", "Focus effects");
            yield return Click("Effects");
            CheckMix(0.75f, 0.95f, 0.5f);
            yield return Capture("Settings");
            GameObject.Find("Music").GetComponent<TitleVolumeSlider>().value = 0;
            CheckMix(0.75f, 0, 0.5f);
            GameObject.Find("Music").GetComponent<TitleVolumeSlider>().value = 18;
            GameObject.Find("Effects").GetComponent<TitleVolumeSlider>().value = 0;
            CheckMix(0.75f, 0.9f, 0);
            GameObject.Find("Master").GetComponent<TitleVolumeSlider>().value = 0;
            CheckMix(0, 0.9f, 0);
            yield return Press(Key.Escape);
            Check(Selection == "Settings", "Cancel");
            CheckMix(0.8f, 1, 1);
            yield return Click("Settings");
            yield return Hover("Contrast");
            CheckHint("흰색");
            yield return Click("Contrast");
            yield return Capture("HighContrast");
            yield return Click("Transitions");
            CheckHint("서서히");
            yield return Click("Motion");
            CheckHint("입항");
            yield return Hover("Transitions");
            CheckHint("움직임 줄이기");
            yield return Capture("Contrast");
            yield return Click("InputTab");
            yield return Press(Key.DownArrow);
            Check(Selection == "RightClick", "Input first row");
            CheckHint("Esc");
            yield return Press(Key.Enter);
            CheckHint("Esc");
            yield return Capture("Recover");
            yield return Hover("Numbers");
            CheckHint("무늬별");
            yield return Hover("Numbers label");
            CheckHint("인양 전용");
            yield return Hover("Numbers");
            CheckHint("[도감]");
            yield return Capture("Numbers");
            yield return Click("Numbers");
            CheckHint("[도감]");
            yield return Hover("EnterKey");
            CheckHint("[일 시작]");
            yield return Click("EnterKey");
            CheckHint("[일 시작]");
            yield return Capture("Controls");
            yield return CheckColorModes();
            yield return Click("AudioTab");
            GameObject.Find("Master").GetComponent<TitleVolumeSlider>().value = 7;
            yield return Click("Music");
            yield return Click("Effects");
            yield return Click("Accept");
            CheckMix(0.35f, 0.5f, 0.5f);
            CheckSavedSettings();
            yield return Click("Settings");
            Check(Selection == "AudioTab", "Remember tab");
            GameObject.Find("Master").GetComponent<TitleVolumeSlider>().value = 16;
            yield return Click("DisplayTab");
            yield return Click("Contrast");
            yield return Click("ColorPicker");
            CheckPreview(ColorVisionMode.Deutan);
            yield return Click("Standard");
            CheckPreview(ColorVisionMode.Standard);
            yield return Click("Accept");
            yield return Click("Back");
            CheckMix(0.35f, 0.5f, 0.5f);
            CheckSavedSettings();
            yield return Click("Depart");
            yield return new WaitForSecondsRealtime(3.25f);
            yield return Capture("Depart");
            yield return Click("SkipStory");
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Click("ShiftPause");
            yield return Click("ShiftTitle");
            yield return new WaitForSecondsRealtime(.55f);
            yield return Click("Storage");
            yield return Capture("Storage");
            yield return Press(Key.Escape);
            int layers = FindObjectsByType<SpriteRenderer>().Length;
            var controller = FindAnyObjectByType<TitleController>();
            for (int i = 0; i < 20; i++)
            {
                controller.enabled = false;
                controller.enabled = true;
                yield return null;
                yield return Click("Storage");
                Check(Selection == "Back", "Open " + i);
                yield return Click("Back");
                Check(Selection == "Storage", "Close " + i);
            }

            Check(FindObjectsByType<SpriteRenderer>().Length == layers, "Reuse");
            var opening = FindAnyObjectByType<HarborOpening>();
            opening.gameObject.SetActive(false);
            opening.gameObject.SetActive(true);
            yield return null;
            Check(opening.HasArrived, "No intro replay");
            yield return Click("Quit");
            Check(Selection == "Back", "Default cancel");
            Check(GameObject.Find("Accept").transform.position.x < GameObject.Find("Back").transform.position.x, "Exit left");
            yield return Capture("Quit");
            yield return Press(Key.Escape);
            Check(Selection == "Quit" && GameObject.Find("Modal") == null, "Quit cancel");
            yield return Click("Quit");
            yield return Press(Key.LeftArrow);
            Check(Selection == "Accept", "Confirm selection");
            Debug.Log($"[Title] complete failures={failures} layers={layers}");
            yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(1);
            Debug.LogError("[Title] Exit failed");
            Application.Quit(1);
        }
    }
}
#endif
