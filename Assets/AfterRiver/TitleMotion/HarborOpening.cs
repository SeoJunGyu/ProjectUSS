using System;
using UnityEngine;

namespace AfterRiver.Presentation
{
    // 타이틀 전용 연출 프리팹. 메뉴 입력과 게임 진행 상태는 호출자가 관리한다.
    [DisallowMultipleComponent]
    public sealed class HarborOpening : MonoBehaviour
    {
        [Serializable]
        public class Sequence
        {
            public int fps;
            public int loopStart;
            public Part[] sprites;
            public Frame[] frames;
        }

        [Serializable]
        public class Part
        {
            public string key;
            public int x, y, w, h;
        }

        [Serializable]
        public class Frame
        {
            // 스프라이트 번호, 왼쪽, 위, 불투명도(0~255) 순으로 반복한다.
            public int[] values;
        }

        [SerializeField] private TextAsset timeline;
        [SerializeField] private Sprite[] sprites;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource ambience;
        [SerializeField] private AudioClip riverScore;
        private AudioSource riverMusic;
        private float mix;
        private float targetMix;
        [SerializeField] private AudioSource crossing;

        private const float PixelsPerUnit = 25f;
        private Sequence sequence;
        private SpriteRenderer[] layers;
        [SerializeField] private Vector2Int titleOffset;
        private double startTime;
        private double visualStart;
        private bool hasArrived;
        private bool reduceMotion;
        private int logoIndex;

        public bool HasArrived => hasArrived;

        // 초상화와 타이틀이 같은 원본 프레임을 공유한다.
        public Sprite GetReaperPose(int frame)
        {
            string key = "pose" + frame;
            int index = Array.FindIndex(sequence.sprites, part => part.key == key);
            return sprites[index];
        }

        public void SetPresentation(bool muteBackground, bool muteEffects, bool reduce)
        {
            music.mute = riverMusic.mute = muteBackground;
            crossing.mute = ambience.mute = muteEffects;
            reduceMotion = reduce;
            if (reduce && isActiveAndEnabled && sequence != null)
            {
                SkipIntro();
                ShowFrame(sequence.loopStart);
            }
        }
        private int currentFrame = -1;
        private int visibleCount;

        private void Awake()
        {
            sequence = JsonUtility.FromJson<Sequence>(timeline.text);
            logoIndex = Array.FindIndex(sequence.sprites, part => part.key == "logo");
            CreateLayers();
            riverMusic = gameObject.AddComponent<AudioSource>();
            riverMusic.clip = riverScore;
            riverMusic.loop = true;
            riverMusic.playOnAwake = false;
            riverMusic.outputAudioMixerGroup = music.outputAudioMixerGroup;
            SetMix(0);
        }

        public void SetRiverMusic(bool playing, bool instant)
        {
            targetMix = playing ? 1 : 0;
            if (playing && !riverMusic.isPlaying) riverMusic.Play();
            if (!playing && !music.isPlaying) music.Play();
            if (instant) SetMix(targetMix);
        }

        // 믹서의 사용자 설정은 유지하고, 장면에 따른 두 곡의 비율만 바꾼다.
        private void SetMix(float amount)
        {
            mix = amount;
            music.volume = .39f * Mathf.Sqrt(1 - mix);
            riverMusic.volume = .31f * Mathf.Sqrt(mix);
            ambience.volume = Mathf.Lerp(.28f, .1f, mix);
            if (mix == 1 && music.isPlaying) music.Stop();
            if (mix == 0 && riverMusic.isPlaying) riverMusic.Stop();
        }

        private void CreateLayers()
        {
            int capacity = 0;
            foreach (Frame frame in sequence.frames)
            {
                capacity = Mathf.Max(capacity, frame.values.Length / 4);
            }

            layers = new SpriteRenderer[capacity];
            for (int i = 0; i < capacity; i++)
            {
                GameObject layer = new GameObject($"Layer {i:00}", typeof(SpriteRenderer));
                layer.layer = gameObject.layer;
                layer.transform.SetParent(transform, false);
                SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
                renderer.sortingOrder = i;
                renderer.enabled = false;
                layers[i] = renderer;
            }
        }

        private void OnEnable()
        {
            startTime = AudioSettings.dspTime + 0.1;
            visualStart = Time.unscaledTimeAsDouble + 0.1;
            music.PlayScheduled(startTime);
            ambience.PlayScheduled(startTime);
            if (hasArrived || reduceMotion)
            {
                StartIdle();
                return;
            }

            crossing.PlayScheduled(startTime);
            ShowFrame(0);
        }

        private void Update()
        {
            if (mix != targetMix)
                SetMix(Mathf.MoveTowards(mix, targetMix, Time.unscaledDeltaTime / 1.35f));
            if (reduceMotion)
            {
                return;
            }

            // 오디오 장치가 없거나 정지해도 메뉴 진입이 막히지 않게 한다.
            double elapsed = AudioSettings.dspTime - startTime;
            double visualTime = Time.unscaledTimeAsDouble - visualStart;
            if (visualTime - elapsed > 0.2)
            {
                elapsed = visualTime;
            }
            if (elapsed < 0)
            {
                return;
            }

            int frame = GetFrameIndex(elapsed);
            hasArrived = frame >= sequence.loopStart;
            ShowFrame(frame);
        }

        private int GetFrameIndex(double elapsed)
        {
            long tick = (long)(elapsed * sequence.fps);
            if (tick < sequence.frames.Length)
            {
                return (int)tick;
            }

            // 입항을 제외하고 정박 이후의 구간만 반복한다.
            int loopLength = sequence.frames.Length - sequence.loopStart;
            return sequence.loopStart + (int)((tick - sequence.loopStart) % loopLength);
        }

        private bool hideLogo;

        public void SetLogoVisible(bool visible)
        {
            hideLogo = !visible;
            int frame = currentFrame;
            if (frame >= 0)
            {
                currentFrame = -1;
                ShowFrame(frame);
            }
        }

        public void SkipIntro()
        {
            if (!isActiveAndEnabled || currentFrame >= sequence.loopStart)
            {
                return;
            }

            crossing.Stop();
            StartIdle();
        }

        private void StartIdle()
        {
            hasArrived = true;
            double introSeconds = (double)sequence.loopStart / sequence.fps;
            startTime = AudioSettings.dspTime - introSeconds;
            visualStart = Time.unscaledTimeAsDouble - introSeconds;
            ShowFrame(sequence.loopStart);
        }

        private void ShowFrame(int index)
        {
            if (currentFrame == index)
            {
                return;
            }

            currentFrame = index;
            int[] values = sequence.frames[index].values;
            bool isTitle = false;
            int count = values.Length / 4;
            for (int i = 0; i < count; i++)
            {
                int offset = i * 4;
                SpriteRenderer layer = layers[i];
                Sprite sprite = sprites[values[offset]];
                if (layer.sprite != sprite)
                {
                    layer.sprite = sprite;
                }

                // 로고 뒤에 그려지는 반짝임도 함께 옮긴다.
                if (values[offset] == logoIndex)
                {
                    isTitle = true;
                }

                int x = values[offset + 1] + (isTitle ? titleOffset.x : 0);
                int y = values[offset + 2] + (isTitle ? titleOffset.y : 0);
                layer.transform.localPosition = new Vector3((x - 160) / PixelsPerUnit,
                    (90 - y) / PixelsPerUnit, 0);
                layer.color = new Color32(255, 255, 255, hideLogo && isTitle ? (byte)0 : (byte)values[offset + 3]);
                if (i >= visibleCount)
                {
                    layer.enabled = true;
                }
            }

            for (int i = count; i < visibleCount; i++)
            {
                layers[i].enabled = false;
            }

            visibleCount = count;
        }

        private void OnDisable()
        {
            music.Stop();
            riverMusic.Stop();
            ambience.Stop();
            crossing.Stop();
            currentFrame = -1;
        }
    }
}
