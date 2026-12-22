#if UNITY_EDITOR || DEBUG || UNITY_INCLUDE_INSTRUMENTATION
using System.Collections;
using System.IO;
using AfterRiver.Presentation;
using UnityEngine;

namespace AfterRiver.Tests
{
    // -checkTitle -checkShift weekFilmEnding 전용. 게임의 AudioListener 출력만 기록한다.
    public sealed class EndingMix : MonoBehaviour
    {
        private float[] samples;
        private volatile int count;
        private int channels;
        private int frequency;

        public void Begin()
        {
            frequency = AudioSettings.outputSampleRate;
            samples = new float[frequency * 46 * 2];
        }

        private void OnAudioFilterRead(float[] data, int channelCount)
        {
            if (samples == null || count + data.Length > samples.Length) return;
            channels = channelCount;
            System.Array.Copy(data, 0, samples, count, data.Length);
            count += data.Length;
        }

        public void Save(string folder)
        {
            int size = count;
            var bytes = new byte[size * sizeof(float)];
            System.Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            File.WriteAllBytes(Path.Combine(folder, "mix.f32"), bytes);
            File.WriteAllText(Path.Combine(folder, "mix.txt"), frequency + " " + channels);
        }
    }

    public sealed partial class TitlePlayCheck
    {
        private IEnumerator FilmEnding()
        {
            string folder = Path.Combine(output, "OrderTake");
            Directory.CreateDirectory(folder);
            var root = FindAnyObjectByType<TitleController>().GetComponent<Canvas>();
            var cam = Camera.main;
            var rt = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var end = new WaitForEndOfFrame();
            var mix = FindAnyObjectByType<AudioListener>().gameObject.AddComponent<EndingMix>();
            yield return Click("ConfirmReport");
            root.renderMode = RenderMode.ScreenSpaceCamera;
            cam.targetTexture = rt;
            root.worldCamera = cam;
            root.planeDistance = 1;
            root.sortingOrder = 200;
            Canvas.ForceUpdateCanvases();
            int frame = 0;
            float start = Time.unscaledTime;
            mix.Begin();
            using (var timing = File.CreateText(Path.Combine(folder, "frames.txt")))
            {
                while (Time.unscaledTime - start < 40.7f)
                {
                    yield return end;
                    float t = Time.unscaledTime - start;
                    if (t < frame / 24f) continue;
                    cam.Render();
                    var old = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                    RenderTexture.active = old;
                    File.WriteAllBytes(Path.Combine(folder, frame + ".jpg"), tex.EncodeToJPG(94));
                    timing.WriteLine(t.ToString("F6", System.Globalization.CultureInfo.InvariantCulture));
                    frame++;
                }
            }
            mix.Save(folder);
            Destroy(mix);
            cam.targetTexture = null;
            root.renderMode = RenderMode.ScreenSpaceOverlay;
            root.worldCamera = null;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(tex);
            Check(ReadShift().IsCleared && GameObject.Find("ReplayEnding") != null, "Final take");
        }
    }
}
#endif
