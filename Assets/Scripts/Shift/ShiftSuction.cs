using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private const float FlyTime = .84f;
        private const float Gap = .115f;
        private const int TraceCount = 8;
        private const int CallClipCount = 3;
        private const int BurstInterval = 5;
        private const int FullGlowChain = 15;
        private const int SecondRingChain = 10;
        private const float MinChargeSeconds = .24f;
        private const float MaxChargeSeconds = .42f;
        private const float SpeedPerChain = .24f;
        private const float MaxWaveSpeed = 2.4f;
        private const float ChainFlightSeconds = .59f;
        private const float ChainStaggerSeconds = .039f;
        private const double ReducedWaveSeconds = .68;
        private const float ShakeSeconds = .24f;
        private const float BurstShakeSeconds = .34f;
        private const float BurstStrength = 15f;
        private readonly RawImage[] wisps = new RawImage[HaulRules.MaxCollected];
        private readonly RawImage[] traces = new RawImage[HaulRules.MaxDirect * TraceCount];
        private readonly RawImage[] motes = new RawImage[48];
        private readonly RawImage[] shockRings = new RawImage[3];
        private readonly RawImage[] swirls = new RawImage[3];
        private readonly Vector2[] origins = new Vector2[HaulRules.MaxCollected];
        private RawImage lightPool;
        private CanvasGroup dim;
        private int absorbed, moving;
        private double arrivalTime;
        private bool closing;
        private GameObject verdict;
        private Text deficit;

        private void BuildSuction()
        {
            dim = Box(transform, "Dusk", 640, 312, 1280, 450, new Color32(1, 6, 18, 170))
                .gameObject.AddComponent<CanvasGroup>();
            dim.alpha = 0;
            dim.gameObject.SetActive(false);
            refillSound = Resources.Load<AudioClip>("FirstShift/RiverRise");
            gearSound = Resources.Load<AudioClip>("FirstShift/Call0");
            for (int i = 0; i < echoesSound.Length; i++) echoesSound[i] = Resources.Load<AudioClip>("FirstShift/Call" + (i + 1));
            lightPool = Art(dim.transform, halo, 640, 233, 274, 264);
            for (int i = 0; i < shockRings.Length; i++)
            {
                shockRings[i] = Art(dim.transform, circle, 640, 233, 182, 56);
                shockRings[i].enabled = false;
            }
            for (int i = 0; i < swirls.Length; i++)
                swirls[i] = Art(dim.transform, circle, 640, 233, 157, 51);
            for (int i = 0; i < traces.Length; i++)
                traces[i] = Art(dim.transform, halo, 0, 0, 46, 46);
            for (int i = 0; i < wisps.Length; i++)
                wisps[i] = Art(dim.transform, atlas, 0, 0, 48, 48);
            for (int i = 0; i < motes.Length; i++)
            {
                motes[i] = Art(dim.transform, marks[i % 3], 0, 0, 13, 13);
                motes[i].enabled = false;
            }
            waveTitle = Label(transform, "ChainTitle", "", 640, 106, 660, 26, Gold, 44);
            waveTitle.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2,-3);
        }

        private const float RiseTime = .58f;
        private readonly float[] ends = new float[HaulRules.BatchSize + 1];
        private readonly Image[] priceBacks = new Image[ShiftProgress.BoardSize];
        private readonly AudioClip[] echoesSound = new AudioClip[CallClipCount];
        private AudioClip refillSound, gearSound;
        private RectTransform riverField;
        private Text waveTitle;
        private int activeWave, kept;
        private bool rising, gearFlash;
        private float flightEnd;
        private bool chainAnnounced;
        private int ChainNumber => activeWave == 0 ? 0 : result.ChainNumber(activeWave);
        private int Intensity => Mathf.Min(CallClipCount, ChainNumber);
        private float ChainGlow => Mathf.InverseLerp(CallClipCount, FullGlowChain, ChainNumber);
        // 일정 연쇄마다 흡입 직전에 숨을 고른다. 구간이 바뀌어도 누적 횟수를 쓴다.
        private float ChargeTime => ChainNumber > 0 && ChainNumber % BurstInterval == 0
            ? Mathf.Lerp(MinChargeSeconds, MaxChargeSeconds, ChainGlow) : 0;
        private AudioClip ChainCall(int number) => echoesSound[Mathf.Min(number, echoesSound.Length) - 1];
        private float WaveSpeed => Mathf.Clamp(1 + (ChainNumber - CallClipCount) * SpeedPerChain, 1, MaxWaveSpeed);
        private float Duration => activeWave == 0 ? FlyTime : ChainFlightSeconds;
        private float Delay(int i)
        {
            if (activeWave > 0) return i * ChainStaggerSeconds;
            if (i < rules.Count) return i * Gap;
            return (rules.Count - 1) * Gap + .55f + (i - rules.Count) / 4 * .082f;
        }

        private void StartSuction()
        {
            moving = 0;
            activeWave = 0;
            int firstWave = result.IsContinuation ? 1 : 0;
            ends[0] = result.IsContinuation ? 0 : .36f;
            arrivalTime = ends[0];
            if (result.Escaped) Play(escapeWind, .66f);
            if (!Motion)
            {
                // 움직임을 줄여도 연쇄별 인원과 발동 물품은 순서대로 읽을 수 있게 한다.
                arrivalTime += result.BatchChains * ReducedWaveSeconds;
                if (!result.IsContinuation && result.initial > 0) Play(gather, .4f);
                return;
            }

            for (activeWave = firstWave; activeWave <= result.BatchChains; activeWave++)
            {
                int size = activeWave == 0 ? Mathf.Max(result.initial, result.gathered) : rules.WaveSize(activeWave);
                float start = activeWave == 0 ? 0 : ends[activeWave - 1];
                float rise = rules.WaveSize(activeWave) > 0 ? RiseTime : 0;
                ends[activeWave] = start + ChargeTime + (Duration + Delay(size - 1) + rise) / WaveSpeed;
            }
            arrivalTime = ends[result.BatchChains];
            dim.gameObject.SetActive(true);
            BeginWave(firstWave);
        }

        private void BeginWave(int wave)
        {
            activeWave = wave;
            rising = gearFlash = chainAnnounced = false;
            absorbed = 0;
            kept = rules.WaveSize(wave);
            moving = wave == 0 ? Mathf.Max(result.gathered, kept) : kept;
            flightEnd = Duration + Delay(moving - 1);
            dim.alpha = 1;
            foreach (var trace in traces) trace.enabled = false;
            for (int i = 0; i < wisps.Length; i++)
            {
                wisps[i].enabled = i < moving;
                if (i >= moving) continue;
                int id = Slot(i);
                origins[i] = face[id].rectTransform.anchoredPosition + Vector2.up * 87;
                wisps[i].rectTransform.anchoredPosition = origins[i];
                wisps[i].rectTransform.localScale = Vector3.one;
                wisps[i].uvRect = face[id].uvRect;
                wisps[i].color = Color.white;
                face[id].enabled = shine[id].enabled = false;
                SetSoulLabel(id, false);
            }
        }

        private void AnnounceChain(int wave)
        {
            int number = result.ChainNumber(wave);
            chainAnnounced = true;
            Play(ChainCall(number), .48f);
            summary.Clear();
            for (int i = 0; i < charms.Length; i++)
            {
                if (data.charms[charms[i] - 1].pull > 0) slotEdges[i].color = Color.clear;
                if ((rules.Triggered(wave) & 1 << i) == 0) continue;
                slotEdges[i].color = Gold;
                knots[i].enabled = true;
                if (summary.Length > 0) summary.Append("  +  ");
                summary.Append(data.charms[charms[i] - 1].name);
            }
            waveTitle.text = $"{number}연쇄    ◆    주변 넋 +{rules.WaveSize(wave)}명";
            guide.text = summary.ToString();
        }

        private int Slot(int i) => activeWave == 0 ? rules[i] : rules.Pick(activeWave, i);

        private void SetSoulLabel(int id, bool show)
        {
            lightTags[id].enabled = amounts[id].enabled = priceBacks[id].enabled = show;
            markBacks[id].enabled = symbols[id].enabled = show;
        }

        private void FillVacancies(float phase)
        {
            if (kept == 0) return;
            if (!rising)
            {
                rising = true;
                Play(refillSound, activeWave == 0 ? .38f : .29f);
                for (int i = 0; i < kept; i++)
                {
                    int id = Slot(i);
                    SetSoul(id, rules.Replacement(activeWave, i));
                    face[id].enabled = shine[id].enabled = true;
                }
            }
            for (int i = 0; i < kept; i++)
            {
                int id = Slot(i);
                float t = Mathf.SmoothStep(0, 1, (phase - (i % 5) * .045f) / .82f);
                float swell = Mathf.Sin(t * Mathf.PI);
                var pos = At(HaulRules.X(id), HaulRules.Y(id));
                var icon = face[id];
                icon.rectTransform.anchoredPosition = pos + Vector2.down * (27 * (1 - t) - 5 * swell);
                icon.rectTransform.localScale = Vector3.one * (t + .4f * swell);
                icon.color = new Color(1, 1, 1, t);
                shine[id].rectTransform.localScale = Vector3.one * (t + .55f * swell);
                var ripple = ring[id];
                ripple.enabled = t > 0 && t < 1;
                ripple.rectTransform.anchoredPosition = pos + Vector2.down * 17;
                ripple.rectTransform.localScale = new Vector3(.22f + t, .12f + t * .23f, 1);
                ripple.color = Color.Lerp(shine[id].color, Color.clear, t);
                SetSoulLabel(id, t > .88f);
            }
        }

        private void ResetWave()
        {
            for (int i = 0; i < moving; i++)
            {
                int id = Slot(i);
                SetSoulLabel(id, true);
                face[id].enabled = shine[id].enabled = true;
                face[id].color = Color.white;
                face[id].rectTransform.localScale = shine[id].rectTransform.localScale = Vector3.one;
                ring[id].enabled = false;
                ring[id].rectTransform.localScale = Vector3.one;
                ring[id].rectTransform.anchoredPosition = At(HaulRules.X(id), HaulRules.Y(id));
            }
            riverField.anchoredPosition = At(640, 360);
            ((RectTransform)dim.transform).anchoredPosition = At(640, 312);
            foreach (var mote in motes) mote.enabled = false;
            foreach (var ripple in shockRings) ripple.enabled = false;
            lightPool.rectTransform.localScale = Vector3.one;
            vessel.transform.localScale = Vector3.one;
            waveTitle.transform.localScale = Vector3.one;
            waveTitle.color = Gold;
            waveTitle.text = "";
        }

        private Vector2 Flight(int i, float t)
        {
            // 살짝 떠오르고, 병목을 감으며 마지막에 가속한다.
            Vector2 start = origins[i];
            Vector2 target = new Vector2(640, -233);
            float bend = Mathf.Sin(t * Mathf.PI);
            float side = i % 2 == 0 ? -1 : 1;
            var pos = Vector2.Lerp(start, target, t * t * (2 - t));
            float lift = Mathf.Clamp(80 + start.y * .24f, 15, 85);
            return pos + new Vector2(side * 58 * Mathf.Sin(2 * Mathf.PI * t), lift) * bend;
        }

        private void AnimateChain(float time)
        {
            // 도깨비불은 병 입구를 따라 돌다 한 번 퍼지고, 현재 차수의 물품만 튀어 오른다.
            for (int i = 0; i < charms.Length; i++)
            {
                if ((rules.Triggered(activeWave) & 1 << i) == 0) continue;
                float up = Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / .41f));
                charmImages[i].rectTransform.anchoredPosition = At(62, 26 - up * 11);
                charmImages[i].rectTransform.localScale = Vector3.one * (1 + .29f * up);
            }
            float glow = ChainGlow;
            bool burst = ChargeTime > 0;
            int count = 6 + Intensity * 6 + Mathf.RoundToInt(glow * 15) + (burst ? 9 : 0);
            Color mint = Mint, gold = Gold;
            for (int i = 0; i < motes.Length; i++)
            {
                var mote = motes[i];
                float t = Mathf.Clamp01((time - .08f * (i % 3)) / .74f);
                mote.enabled = i < count && t > 0 && t < 1;
                if (!mote.enabled) continue;
                float angle = i * 2.4f + t * (i < 24 ? 3.5f : -2.6f);
                float arc = Mathf.Sin(t * Mathf.PI);
                float r = 26 + (Intensity * 31 + 52 + i % 5 * 15 + 78 * glow + (burst ? 78 : 0)) * arc;
                float height = Mathf.Sin(angle) * r * .45f + arc * 28;
                mote.rectTransform.anchoredPosition = new Vector2(640 + Mathf.Cos(angle) * r, -232 + height);
                Color color = i % 3 == 0 ? mint : gold;
                color.a = arc;
                mote.color = color;
                mote.rectTransform.localScale = Vector3.one * (.4f + arc * (.83f + glow * .26f));
            }
            if (glow <= 0) return;
            // 충격파는 병을 중심으로 수면을 타고 퍼진다. 밝기는 가장자리로 갈수록 줄인다.
            int rings = burst ? shockRings.Length : ChainNumber >= SecondRingChain ? 2 : 1;
            for (int i = 0; i < rings; i++)
            {
                var ripple = shockRings[i];
                float t = Mathf.Clamp01((time - i * .11f) / .8f);
                ripple.enabled = t > 0 && t < 1;
                if (!ripple.enabled) continue;
                float spread = 1 - (1 - t) * (1 - t);
                float radius = .42f + spread * (1.25f + 1.15f * glow + (burst ? 1.45f : 0));
                ripple.rectTransform.localScale = new Vector3(radius, radius * .8f, 1);
                Color tint = i == 1 ? mint : gold;
                tint.a = (1 - t) * (burst ? .78f : .38f);
                ripple.color = tint;
            }
        }

        private void ChargeVessel(float t)
        {
            float pull = Mathf.SmoothStep(0, 1, t);
            dim.alpha = .42f + .58f * pull;
            vessel.transform.localScale = Vector3.one * (1 - .18f * pull);
            lightPool.rectTransform.localScale = Vector3.one * (1.5f - 1.08f * pull);
            lightPool.color = Color.Lerp(Mint, Gold, pull);
            for (int i = 0; i < swirls.Length; i++)
            {
                var arc = swirls[i];
                arc.rectTransform.anchoredPosition = At(640, 233);
                arc.rectTransform.localRotation = Quaternion.identity;
                arc.rectTransform.localScale = Vector3.one * (.32f + (1 - pull) * (1.25f + i * .92f));
                arc.color = Color.Lerp(Mint, Gold, pull);
            }
            for (int i = 0; i < 18; i++)
            {
                var mote = motes[i];
                float angle = i * Mathf.PI / 9 + t * 1.6f;
                float distance = (1 - pull) * (260 + 36 * (i % 4)) + 14;
                mote.enabled = true;
                mote.rectTransform.anchoredPosition = At(640 + Mathf.Cos(angle) * distance,
                    233 + Mathf.Sin(angle) * distance * .46f);
                mote.rectTransform.localScale = Vector3.one * (.6f + .6f * pull);
                mote.color = i % 2 == 0 ? Gold : Mint;
            }
        }

        private void ShakeRiver(float seconds, bool burst)
        {
            // 가속된 연쇄에서도 충격의 길이는 실제 시간 기준으로 유지하고 상단 UI는 고정한다.
            float t = Mathf.Clamp01(seconds / (burst ? BurstShakeSeconds : ShakeSeconds));
            float kick = Mathf.Sin(t * Mathf.PI) * (1 - t);
            float strength = burst ? BurstStrength : 4 + Intensity * 2;
            var shake = new Vector2(Mathf.Sin(32 * t), Mathf.Sin(23 * t)) * strength * kick;
            riverField.anchoredPosition = At(640, 360) + shake;
            ((RectTransform)dim.transform).anchoredPosition = At(640, 312) + shake;
            waveTitle.transform.localScale = Vector3.one * (1 + (burst ? .42f : .23f) * kick);
            waveTitle.color = Color.Lerp(Gold, Color.white, burst ? kick : 0);
        }

        private void AnimateSuction(double elapsed)
        {
            if (!Motion)
            {
                while (activeWave < result.BatchChains && elapsed >= ends[0] + activeWave * ReducedWaveSeconds)
                    AnnounceChain(++activeWave);
                if (elapsed >= arrivalTime) waveTitle.text = "";
                return;
            }
            while (activeWave < result.BatchChains && elapsed >= ends[activeWave])
            {
                FillVacancies(1);
                ResetWave();
                BeginWave(activeWave + 1);
            }
            float charge = ChargeTime;
            float seconds = (float)elapsed - (activeWave == 0 ? 0 : ends[activeWave - 1]) - charge;
            if (seconds < 0 && charge > 0)
            {
                ChargeVessel(1 + seconds / charge);
                return;
            }
            if (activeWave > 0 && !chainAnnounced) AnnounceChain(activeWave);
            float time = seconds * WaveSpeed;
            float impact = activeWave > 0 ? seconds : time - Delay(rules.Count);
            bool gear = activeWave == 0 && kept > rules.Count;
            if (gear && !gearFlash && impact >= 0)
            {
                gearFlash = true;
                waveTitle.text = $"주변 인양    ◆    +{kept - rules.Count}명";
                Play(gearSound, .45f);
            }
            if (activeWave > 0 || gear) ShakeRiver(impact, charge > 0);
            if (activeWave > 0) AnimateChain(time);
            if (time >= flightEnd) FillVacancies(Mathf.Clamp01((time - flightEnd) / RiseTime));
            if (elapsed >= arrivalTime) waveTitle.text = "";
            float pulse = 0;
            for (int i = 0; i < moving; i++)
            {
                float t = Mathf.Clamp01((time - Delay(i)) / Duration);
                if (i >= kept)
                {
                    // 놓친 넋은 병목에서 각자의 자리로 되돌아간다.
                    wisps[i].rectTransform.anchoredPosition = Flight(i, 1 - Mathf.Sqrt(t));
                    wisps[i].rectTransform.localScale = Vector3.one * (.38f + .62f * Mathf.Sqrt(t));
                    continue;
                }
                if (i < kept)
                {
                    wisps[i].rectTransform.anchoredPosition = Flight(i, t);
                    float scale = 1 + .36f * Mathf.Sin(t * Mathf.PI) - Mathf.Pow(t, 5);
                    wisps[i].rectTransform.localScale = Vector3.one * scale;
                    if (t >= 1 && absorbed == i)
                    {
                        if (i == 0) Play(gather, .42f);
                        if (i < rules.Count || (i - rules.Count) % 4 == 0) Play(drops[i % drops.Length], .25f);
                        absorbed++;
                    }
                    pulse = Mathf.Max(pulse, Mathf.Clamp01(1 - Mathf.Abs(time - Delay(i) - Duration) * 8));
                }
                if (i >= HaulRules.MaxDirect) continue;
                for (int j = 0; j < TraceCount; j++)
                {
                    var trace = traces[i * TraceCount + j];
                    float u = t - (j + 1) * .022f;
                    trace.enabled = (activeWave > 0 || i < rules.Count) && u > 0 && t < 1;
                    if (!trace.enabled) continue;
                    trace.rectTransform.anchoredPosition = Flight(i, u);
                    trace.rectTransform.localScale = Vector3.one * (1 - j * .112f);
                    trace.color = shine[Slot(i)].color;
                }
            }
            float flare = charge > 0 ? 1 - Mathf.Clamp01(seconds / .28f) : 0;
            vessel.transform.localScale = Vector3.one * (1 + .19f * pulse + .17f * flare);
            lightPool.rectTransform.localScale = Vector3.one * (1 + .26f * ChainGlow + .52f * flare);
            lightPool.color = Color.Lerp(Mint, Gold, pulse + flare);
            dim.alpha = 1 - Mathf.SmoothStep(0, 1, (time - flightEnd + .07f) / .41f);
            for (int i = 0; i < swirls.Length; i++)
            {
                float phase = Mathf.Repeat(time * 1.65f + i / 3f, 1);
                var arc = swirls[i];
                arc.rectTransform.anchoredPosition = new Vector2(640, -233 + 76 * (1 - phase));
                arc.rectTransform.localScale = Vector3.one * (1.24f - phase);
                arc.rectTransform.localRotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(phase * 6));
                arc.color = new Color(.68f, .98f, 1, Mathf.Sin(phase * Mathf.PI) * .82f);
            }
        }

        private void StopSuction()
        {
            ResetWave();
            moving = 0;
            dim.alpha = 0;
            dim.gameObject.SetActive(false);
            foreach (var wisp in wisps) wisp.enabled = false;
            foreach (var trace in traces) trace.enabled = false;
        }
    }
}
