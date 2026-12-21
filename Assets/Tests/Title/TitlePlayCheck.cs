#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using System.IO;
using AfterRiver.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace AfterRiver.Tests
{
    // 검사용 개발 빌드에서만 -checkTitle 인자로 실행한다.
    public sealed class TitlePlayCheck : MonoBehaviour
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
            yield return new WaitForSecondsRealtime(24);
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
                Check(group.audioMixer == mixer && group.name == (source.loop ? "BGM" : "SFX"), source.clip.name);
                Check(source.mute == (master * (source.loop ? music : effects) == 0), "Mute " + source.clip.name);
                if (source.loop && AudioSettings.dspTime > 0.3)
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
            yield return CheckPeak(data, "Music off", false);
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
            Check(Selection == "Ledger", "Locked slot");
            yield return Press(Key.Enter);
            Check(Selection == "Back", "Keyboard submit");
            yield return Capture("Ledger");
            yield return Press(Key.Escape);
            Check(Selection == "Ledger", "Focus restore");
            yield return Click("Settings");
            Check(Selection == "Master", "Open settings");
            Check(GameObject.Find("Accept").transform.position.x < GameObject.Find("Back").transform.position.x, "Apply left");
            CheckMix(0.8f, 1, 1);
            yield return CheckListener();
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
            yield return Press(Key.RightArrow);
            yield return Click("Music");
            yield return Click("Effects");
            yield return Click("Motion");
            yield return Click("Accept");
            CheckMix(0.85f, 0.5f, 0.5f);
            yield return Click("Settings");
            Check(GameObject.Find("Master").GetComponent<TitleVolumeSlider>().Level == 85, "Apply");
            Check(GameObject.Find("Music").GetComponent<TitleVolumeSlider>().Level == 50, "Music");
            Check(GameObject.Find("Effects").GetComponent<TitleVolumeSlider>().Level == 50, "Effects");
            yield return Click("Motion");
            yield return Click("Accept");
            yield return Click("Depart");
            yield return Capture("Depart");
            yield return Click("Back");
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
                yield return Click("Ledger");
                Check(Selection == "Back", "Open " + i);
                yield return Click("Back");
                Check(Selection == "Ledger", "Close " + i);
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
